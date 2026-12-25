using BrfOnline.Controllers;
using BrfOnline.Data;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.IBCD;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrfOnline.Tests;

public class IBCDServiceTests
{
    private sealed class TestDbContextFactory(DbContextOptions<AppDbContext> options)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => new(options);
    }

    private static (AppDbContext Db, IBCDService Service, IBCDController Controller) CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"IBCDTest_{Guid.NewGuid():N}")
            .Options;
        var factory = new TestDbContextFactory(options);
        var db = factory.CreateDbContext();
        var service = new IBCDService(factory);
        var controller = new IBCDController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        return (db, service, controller);
    }

    [Fact]
    public async Task QuestionsCrud_SupportsLongTextCheckboxAndGroupSubQuestions()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        // Invalid Checkbox without options (422)
        var invalidCheckbox = await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest
        {
            Label = "Pilih dampak",
            Type = IBCDQuestionType.Checkbox,
            OrderIndex = 1,
            Options = []
        });
        Assert.False(invalidCheckbox.IsSuccess);
        Assert.Equal(422, invalidCheckbox.StatusCode);

        // Create Group (parent for a, b, c)
        var group = await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest
        {
            Label = "Analisis Kesiapan",
            Type = IBCDQuestionType.Group,
            OrderIndex = 2
        });
        Assert.True(group.IsSuccess);
        Assert.Equal(201, group.StatusCode);

        // Sub-question a (LongText)
        var subA = await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest
        {
            ParentQuestionId = group.Data!.Id,
            Label = "Kesiapan data",
            Type = IBCDQuestionType.LongText,
            OrderIndex = 1,
            IsRequired = true
        });
        Assert.True(subA.IsSuccess);

        // Sub-question b (Checkbox)
        var subB = await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest
        {
            ParentQuestionId = group.Data.Id,
            Label = "Pihak terdampak",
            Type = IBCDQuestionType.Checkbox,
            OrderIndex = 2,
            Options =
            [
                new() { Label = "Operasional", OrderIndex = 1, IsActive = true },
                new() { Label = "Keuangan", OrderIndex = 2, IsActive = true }
            ]
        });
        Assert.True(subB.IsSuccess);
        Assert.Equal(2, subB.Data!.Options.Count);

        // Cannot nest under non-Group question (422)
        var badChild = await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest
        {
            ParentQuestionId = subA.Data!.Id,
            Label = "Sub ilegal",
            Type = IBCDQuestionType.LongText,
            OrderIndex = 1
        });
        Assert.False(badChild.IsSuccess);
        Assert.Equal(422, badChild.StatusCode);

        // Save answers (LongText + multi-select Checkbox)
        var responseId = Guid.NewGuid();
        var saveRes = await service.SaveAnswersAsync(new IBCDSaveAnswersRequest
        {
            FormResponseId = responseId,
            Answers =
            [
                new() { IBCDQuestionId = subA.Data.Id, TextValue = "Data tersedia di ERP." },
                new()
                {
                    IBCDQuestionId = subB.Data.Id,
                    SelectedOptionIds = subB.Data.Options.Select(o => o.Id).ToList()
                }
            ]
        });
        Assert.True(saveRes.IsSuccess);
        Assert.Equal(3, saveRes.Data!.Count);

        // Read back answers
        var loadedAnswers = await service.GetAnswersAsync(responseId);
        Assert.True(loadedAnswers.IsSuccess);
        Assert.Equal(3, loadedAnswers.Data!.Count);

        // Soft delete question that already has answers
        var deleteRes = await service.DeleteQuestionAsync(subA.Data.Id);
        Assert.True(deleteRes.IsSuccess);

        var activeTree = await service.GetQuestionsTreeAsync(new IBCDQuestionQuery { IncludeInactive = false });
        Assert.True(activeTree.IsSuccess);
        Assert.Single(activeTree.Data!);
        Assert.Single(activeTree.Data![0].SubQuestions); // Only subB remains active

        var fullTree = await service.GetQuestionsTreeAsync(new IBCDQuestionQuery { IncludeInactive = true });
        Assert.Equal(2, fullTree.Data![0].SubQuestions.Count);
        Assert.False(fullTree.Data[0].SubQuestions.First(s => s.Id == subA.Data.Id).IsActive);
    }

    [Fact]
    public async Task IBCDController_Endpoints_ReturnExpectedStatusCodes()
    {
        var (db, _, controller) = CreateContext();
        await using var _ = db;

        var createAction = await controller.CreateQuestion(new IBCDQuestionUpsertRequest
        {
            Label = "Ringkasan manfaat bisnis",
            Type = IBCDQuestionType.LongText,
            OrderIndex = 1,
            IsRequired = true
        }, CancellationToken.None);

        var createdObj = Assert.IsType<ObjectResult>(createAction);
        Assert.Equal(201, createdObj.StatusCode);
        var createdDto = Assert.IsType<IBCDQuestionDto>(createdObj.Value);

        var listAction = await controller.GetQuestions(new IBCDQuestionQuery(), CancellationToken.None);
        var listObj = Assert.IsType<OkObjectResult>(listAction);
        var list = Assert.IsType<List<IBCDQuestionDto>>(listObj.Value);
        Assert.Single(list);

        var deleteAction = await controller.DeleteQuestion(createdDto.Id, CancellationToken.None);
        Assert.IsType<NoContentResult>(deleteAction);
    }

    [Fact]
    public async Task ReorderQuestions_UpdatesOrderIndexCorrectly()
    {
        var (db, service, _) = CreateContext();
        await using var _ = db;

        var q1 = (await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest { Label = "Pertama", Type = IBCDQuestionType.LongText, OrderIndex = 1 })).Data!;
        var q2 = (await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest { Label = "Kedua", Type = IBCDQuestionType.LongText, OrderIndex = 2 })).Data!;
        var q3 = (await service.CreateQuestionAsync(new IBCDQuestionUpsertRequest { Label = "Ketiga", Type = IBCDQuestionType.LongText, OrderIndex = 3 })).Data!;

        var reorder = await service.ReorderQuestionsAsync([q3.Id, q1.Id, q2.Id]);
        Assert.True(reorder.IsSuccess);

        var tree = await service.GetQuestionsTreeAsync(new IBCDQuestionQuery());
        Assert.Equal([q3.Id, q1.Id, q2.Id], tree.Data!.Select(x => x.Id).ToArray());
        Assert.Equal([1, 2, 3], tree.Data!.Select(x => x.OrderIndex).ToArray());
    }
}
