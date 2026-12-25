using System.Text.Json.Serialization;

namespace BrfOnline.Entities;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum IBCDQuestionType
{
  LongText,
  Checkbox,
  Group
}

public class IBCDQuestion : BaseEntity
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public Guid FormTemplateId { get; set; }

  // Self-referencing untuk case sub-pertanyaan (a, b, c)
  // null = pertanyaan utama, terisi = sub-pertanyaan
  public Guid? ParentQuestionId { get; set; }
  public IBCDQuestion? ParentQuestion { get; set; }
  public List<IBCDQuestion> SubQuestions { get; set; } = [];

  public required string Label { get; set; }
  public string? Description { get; set; }
  public IBCDQuestionType Type { get; set; } = IBCDQuestionType.LongText;
  public int OrderIndex { get; set; }
  public bool IsRequired { get; set; }
  public bool IsActive { get; set; } = true;
  public List<IBCDQuestionOption> Options { get; set; } = [];
}

public class IBCDQuestionOption : BaseEntity
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public required Guid IBCDQuestionId { get; set; }
  public IBCDQuestion? Question { get; set; }

  public required string Label { get; set; }
  public int OrderIndex { get; set; }
  public bool IsActive { get; set; } = true;
}

public class IBCDAnswer : BaseEntity
{
  public Guid Id { get; set; } = Guid.NewGuid();
  public required Guid FormResponseId { get; set; }
  public required Guid IBCDQuestionId { get; set; }
  public IBCDQuestion? Question { get; set; }

  // Untuk text panjang
  public string? TextValue { get; set; }

  // Untuk checkbox (null jika bukan checkbox)
  public Guid? SelectedOptionId { get; set; }
  public IBCDQuestionOption? SelectedOption { get; set; }
}
