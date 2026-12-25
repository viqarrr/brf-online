using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Entities;
using BrfOnline.Services.Brf;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BrfOnline.Data;

/// <summary>
/// Idempotent database seeder untuk seluruh entitas domain (Roles, Departements, Users, UsersAuth, Brfs, QuestionRatePriorities, RatePriorities).
/// </summary>
public static class DbSeeder
{
    public const string DefaultSeedPassword = "Password123!";

    private static readonly (string Code, string Name, string Description)[] DefaultRoles =
    [
        ("PEMOHON", "Pemohon", "Pengaju dokumen BRF dari unit bisnis"),
        ("BSOL", "Business Solution", "Reviewer kesimpulan, penilai, dan pemantau ranking BRF"),
        ("ADMIN", "Admin", "Administrator sistem, kriteria penilaian, dan master data")
    ];

    private static readonly (string Code, string Name, string Description)[] DefaultDepartments =
    [
        ("IT-OPS", "IT & Digital Operations", "Operasional IT dan infrastruktur digital"),
        ("EXPL", "Eksplorasi & Pengembangan", "Fungsi eksplorasi dan pengembangan lapangan"),
        ("PROD", "Operasi Produksi", "Fungsi operasional produksi harian"),
        ("HSSE", "HSSE & Keberlanjutan", "Health, Safety, Security, and Environment"),
        ("FIN", "Keuangan & Supply Chain", "Fungsi keuangan, anggaran, dan pengadaan"),
        ("BSOL", "Business Solution", "Tim analis dan solusi bisnis IT")
    ];

    private static readonly (Guid Id, string Question, int PriorityPercentage)[] DefaultQuestions =
    [
        (Guid.Parse("33333333-3333-3333-3333-333333333301"), "Business Value - Nilai tambah dan efisiensi bisnis yang dihasilkan", 30),
        (Guid.Parse("33333333-3333-3333-3333-333333333302"), "Urgensi - Tingkat kedaruratan operasional atau kepatuhan", 25),
        (Guid.Parse("33333333-3333-3333-3333-333333333303"), "Alignment RK/WP&B - Keselarasan dengan Rencana Kerja dan WP&B", 20),
        (Guid.Parse("33333333-3333-3333-3333-333333333304"), "Jumlah Pengguna - Cakupan jumlah pengguna terdampak", 15),
        (Guid.Parse("33333333-3333-3333-3333-333333333305"), "Kelayakan Dana/Biaya - Kewajaran estimasi dana terhadap manfaat", 10)
    ];

    public static async Task<bool> SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var dbFactory = sp.GetRequiredService<IDbContextFactory<AppDbContext>>();
        var passwordHasher = sp.GetRequiredService<IPasswordHasher<UsersAuth>>();
        var logger = sp.GetService<ILoggerFactory>()?.CreateLogger(typeof(DbSeeder));

        await using var db = await dbFactory.CreateDbContextAsync(ct);

        if (db.Database.IsRelational())
        {
            if (!await db.Database.CanConnectAsync(ct))
            {
                logger?.LogError("Database belum dapat diakses; pastikan SQL Server berjalan dan ConnectionStrings:DefaultConnection valid.");
                return false;
            }

            var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
            if (pending.Count > 0)
            {
                logger?.LogError(
                    "Masih ada {Count} pending EF Core migration ({Migrations}). Jalankan 'dotnet ef database update --project src/BrfOnline' terlebih dahulu.",
                    pending.Count,
                    string.Join(", ", pending));
                return false;
            }
        }

        await SeedAsync(db, passwordHasher, logger, ct);
        return true;
    }

    public static async Task SeedAsync(
        AppDbContext db,
        IPasswordHasher<UsersAuth> passwordHasher,
        ILogger? logger = null,
        CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var rolesByKey = await SeedRolesAsync(db, now, ct);
        var deptsByCode = await SeedDepartmentsAsync(db, now, ct);
        var usersAdded = await SeedUsersAsync(db, rolesByKey, deptsByCode, passwordHasher, logger, now, ct);
        await SeedBrfsAsync(db, ct);
        await SeedQuestionRatePrioritiesAsync(db, now, ct);
        await SeedRatePrioritiesAsync(db, now, ct);
        await SeedAnnouncementsAsync(db, now, ct);
        await SeedTimelinesAsync(db, now, ct);
        await SeedIBCDQuestionsAsync(db, now, ct);

        logger?.LogInformation("Seeding database BRF Online selesai. Users baru ditambahkan: {UsersAdded}.", usersAdded);
    }

    private static async Task<Dictionary<string, Roles>> SeedRolesAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var existing = await db.Roles.ToListAsync(ct);
        var byCode = existing.ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var (code, name, description) in DefaultRoles)
        {
            if (byCode.ContainsKey(code))
            {
                continue;
            }

            var role = new Roles
            {
                Id = Guid.NewGuid(),
                Code = code,
                Name = name,
                Description = description,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Roles.Add(role);
            byCode[code] = role;
        }

        await db.SaveChangesAsync(ct);

        var lookup = new Dictionary<string, Roles>(StringComparer.OrdinalIgnoreCase);
        foreach (var role in byCode.Values)
        {
            lookup[role.Code] = role;
            lookup[role.Name] = role;
        }
        return lookup;
    }

    private static async Task<Dictionary<string, Departements>> SeedDepartmentsAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var existing = await db.Departements.ToListAsync(ct);
        var byCode = existing.ToDictionary(d => d.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var (code, name, description) in DefaultDepartments)
        {
            if (byCode.ContainsKey(code))
            {
                continue;
            }

            var dept = new Departements
            {
                Id = Guid.NewGuid(),
                Code = code,
                Name = name,
                Description = description,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Departements.Add(dept);
            byCode[code] = dept;
        }

        await db.SaveChangesAsync(ct);
        return byCode;
    }

    private static async Task<int> SeedUsersAsync(
        AppDbContext db,
        Dictionary<string, Roles> rolesByKey,
        Dictionary<string, Departements> deptsByCode,
        IPasswordHasher<UsersAuth> passwordHasher,
        ILogger? logger,
        DateTime now,
        CancellationToken ct)
    {
        var existingEmails = await db.UsersAuth
            .AsNoTracking()
            .Select(a => a.Email)
            .ToListAsync(ct);
        var emailSet = new HashSet<string>(existingEmails, StringComparer.OrdinalIgnoreCase);

        var addedCount = 0;
        foreach (var mock in MockUsers.All)
        {
            var email = mock.Email.Trim().ToLowerInvariant();
            if (emailSet.Contains(email))
            {
                continue;
            }

            var role = ResolveRole(rolesByKey, mock.Role);
            if (role is null || !deptsByCode.TryGetValue(mock.DepartmentId, out var dept))
            {
                logger?.LogWarning(
                    "User seed '{Email}' dilewati karena Role '{Role}' atau Department '{Dept}' tidak ditemukan.",
                    email,
                    mock.Role,
                    mock.DepartmentId);
                continue;
            }

            var user = new Users
            {
                Id = Guid.NewGuid(),
                FullName = mock.Name,
                Description = $"Akun seed ({mock.Role})",
                IsActive = true,
                RoleId = role.Id,
                DepartmentId = dept.Id,
                CreatedAt = now,
                UpdatedAt = now
            };

            var auth = new UsersAuth
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Email = email,
                PasswordHash = string.Empty,
                Otp = "123456",
                CreatedAt = now,
                UpdatedAt = now
            };
            auth.PasswordHash = passwordHasher.HashPassword(auth, DefaultSeedPassword);

            db.Users.Add(user);
            db.UsersAuth.Add(auth);
            emailSet.Add(email);
            addedCount++;
        }

        await db.SaveChangesAsync(ct);
        return addedCount;
    }

    private static Roles? ResolveRole(Dictionary<string, Roles> rolesByKey, string mockRole)
    {
        if (rolesByKey.TryGetValue(mockRole, out var direct))
        {
            return direct;
        }

        var mappedCode = mockRole.Trim().ToUpperInvariant() switch
        {
            "ADMIN" => "ADMIN",
            "BUSINESS SOLUTION" or "BSOL" => "BSOL",
            "PEMOHON" or "USER" => "PEMOHON",
            _ => mockRole
        };

        return rolesByKey.GetValueOrDefault(mappedCode);
    }

    private static async Task SeedBrfsAsync(AppDbContext db, CancellationToken ct)
    {
        var existingIds = await db.Brfs
            .AsNoTracking()
            .Select(b => b.Id)
            .ToListAsync(ct);
        var idSet = new HashSet<Guid>(existingIds);

        var added = false;
        foreach (var brf in BrfStore.CreateSampleBrfs())
        {
            if (idSet.Contains(brf.Id))
            {
                continue;
            }

            db.Brfs.Add(brf);
            idSet.Add(brf.Id);
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedQuestionRatePrioritiesAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var existing = await db.QuestionRatePriorities
            .AsNoTracking()
            .Select(q => new { q.Id, q.Question })
            .ToListAsync(ct);
        var idSet = new HashSet<Guid>(existing.Select(x => x.Id));
        var questionSet = new HashSet<string>(existing.Select(x => x.Question), StringComparer.OrdinalIgnoreCase);

        var added = false;
        foreach (var (id, question, percentage) in DefaultQuestions)
        {
            if (idSet.Contains(id) || questionSet.Contains(question))
            {
                continue;
            }

            db.QuestionRatePriorities.Add(new QuestionRatePriorities
            {
                Id = id,
                Question = question,
                PriorityPercentage = percentage,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedRatePrioritiesAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var scoredBrfId = Guid.Parse("11111111-1111-1111-1111-111111111101");
        if (!await db.Brfs.AsNoTracking().AnyAsync(b => b.Id == scoredBrfId, ct))
        {
            return;
        }

        var questionIds = await db.QuestionRatePriorities
            .AsNoTracking()
            .Select(q => q.Id)
            .ToListAsync(ct);
        var questionSet = new HashSet<Guid>(questionIds);

        var existingPairs = await db.RatePriorities
            .AsNoTracking()
            .Where(r => r.BrfId == scoredBrfId)
            .Select(r => r.QuestionRatePriorityId)
            .ToListAsync(ct);
        var existingSet = new HashSet<Guid>(existingPairs);

        (Guid QuestionId, int Rate)[] sampleRates =
        [
            (DefaultQuestions[0].Id, 5),
            (DefaultQuestions[1].Id, 3),
            (DefaultQuestions[2].Id, 2),
            (DefaultQuestions[3].Id, 2),
            (DefaultQuestions[4].Id, 4)
        ];

        var added = false;
        foreach (var (questionId, rate) in sampleRates)
        {
            if (!questionSet.Contains(questionId) || existingSet.Contains(questionId))
            {
                continue;
            }

            db.RatePriorities.Add(new RatePriorities
            {
                Id = Guid.NewGuid(),
                BrfId = scoredBrfId,
                QuestionRatePriorityId = questionId,
                Rate = rate,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedAnnouncementsAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var existingIds = await db.Announcements
            .AsNoTracking()
            .Select(a => a.Id)
            .ToListAsync(ct);
        var idSet = new HashSet<Guid>(existingIds);

        Announcement[] samples =
        [
            new()
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444401"),
                Title = "Jadwal Batas Pengajuan BRF Kuartal Berjalan",
                Category = "Penting",
                IsPinned = true,
                IsPublished = true,
                PublishedAt = now.AddDays(-2),
                CreatedBy = "Business Solution",
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddDays(-2),
                ContentMarkdown = """
                    **Perhatian seluruh Pemohon:** pastikan dokumen BRF telah dilengkapi sebelum status diubah menjadi **Final**.

                    Hal yang wajib diperiksa sebelum finalisasi:
                    - Latar belakang kebutuhan bisnis dan dampak jika tidak terpenuhi.
                    - Dokumen pendukung (**SOP / TKO** dan sumber data).
                    - Target kuartal dan ketersediaan anggaran.

                    Urutan proses setelah finalisasi:
                    1. Review oleh tim **Business Solution** (`Final` → `Reviewed`).
                    2. Penilaian prioritas berbobot (`Reviewed` → `Scored`).
                    3. Pemeringkatan pada menu **Ranking BRF**.
                    """
            },
            new()
            {
                Id = Guid.Parse("44444444-4444-4444-4444-444444444402"),
                Title = "Panduan Penulisan Usulan BRF yang Efektif",
                Category = "Info",
                IsPinned = false,
                IsPublished = true,
                PublishedAt = now.AddDays(-1),
                CreatedBy = "Admin",
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1),
                ContentMarkdown = """
                    Gunakan data kuantitatif agar skor penilaian lebih akurat:
                    - Sertakan estimasi penghematan waktu atau biaya operasional.
                    - Jelaskan keterkaitan dengan **RK/WP&B** apabila tersedia.
                    """
            }
        ];

        var added = false;
        foreach (var item in samples)
        {
            if (idSet.Contains(item.Id))
            {
                continue;
            }

            db.Announcements.Add(item);
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedTimelinesAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var existingSequences = await db.Timelines
            .AsNoTracking()
            .Select(t => t.Sequence)
            .ToListAsync(ct);
        var sequenceSet = new HashSet<int>(existingSequences);
        var today = DateOnly.FromDateTime(now);

        Timeline[] samples =
        [
            new()
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555501"),
                Question = "Pengajuan & Finalisasi Dokumen BRF",
                Sequence = 1,
                StartDate = today.AddDays(-7),
                EndDate = today.AddDays(7),
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555502"),
                Question = "Review Kelengkapan oleh Business Solution",
                Sequence = 2,
                StartDate = today.AddDays(8),
                EndDate = today.AddDays(14),
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = Guid.Parse("55555555-5555-5555-5555-555555555503"),
                Question = "Penilaian Prioritas & Pemeringkatan BRF",
                Sequence = 3,
                StartDate = today.AddDays(15),
                EndDate = today.AddDays(21),
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            }
        ];

        var added = false;
        foreach (var item in samples)
        {
            if (sequenceSet.Contains(item.Sequence))
            {
                continue;
            }

            db.Timelines.Add(item);
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }

    private static async Task SeedIBCDQuestionsAsync(
        AppDbContext db,
        DateTime now,
        CancellationToken ct)
    {
        var templateId = IBCDDefaults.DefaultFormTemplateId;
        var existingIds = await db.IBCDQuestions
            .AsNoTracking()
            .Where(q => q.FormTemplateId == templateId)
            .Select(q => q.Id)
            .ToListAsync(ct);
        var idSet = new HashSet<Guid>(existingIds);

        var q1Id = Guid.Parse("66666666-6666-6666-6666-666666660101");
        var q2Id = Guid.Parse("66666666-6666-6666-6666-666666660102");
        var q3Id = Guid.Parse("66666666-6666-6666-6666-666666660103");
        var q3aId = Guid.Parse("66666666-6666-6666-6666-666666660104");
        var q3bId = Guid.Parse("66666666-6666-6666-6666-666666660105");
        var q3cId = Guid.Parse("66666666-6666-6666-6666-666666660106");

        var added = false;

        if (!idSet.Contains(q1Id))
        {
            db.IBCDQuestions.Add(new IBCDQuestion
            {
                Id = q1Id,
                FormTemplateId = templateId,
                Label = "Jelaskan latar belakang dan kebutuhan bisnis utama yang mendasari usulan ini.",
                Type = IBCDQuestionType.LongText,
                OrderIndex = 1,
                IsRequired = true,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            added = true;
        }

        if (!idSet.Contains(q2Id))
        {
            db.IBCDQuestions.Add(new IBCDQuestion
            {
                Id = q2Id,
                FormTemplateId = templateId,
                Label = "Pilih dampak operasional yang diharapkan dari implementasi solusi ini.",
                Type = IBCDQuestionType.Checkbox,
                OrderIndex = 2,
                IsRequired = true,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now,
                Options =
                [
                    new IBCDQuestionOption
                    {
                        Id = Guid.Parse("66666666-6666-6666-6666-666666660201"),
                        IBCDQuestionId = q2Id,
                        Label = "Efisiensi waktu proses",
                        OrderIndex = 1,
                        IsActive = true,
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    new IBCDQuestionOption
                    {
                        Id = Guid.Parse("66666666-6666-6666-6666-666666660202"),
                        IBCDQuestionId = q2Id,
                        Label = "Pengurangan biaya operasional",
                        OrderIndex = 2,
                        IsActive = true,
                        CreatedAt = now,
                        UpdatedAt = now
                    },
                    new IBCDQuestionOption
                    {
                        Id = Guid.Parse("66666666-6666-6666-6666-666666660203"),
                        IBCDQuestionId = q2Id,
                        Label = "Peningkatan kepatuhan regulasi / SOP",
                        OrderIndex = 3,
                        IsActive = true,
                        CreatedAt = now,
                        UpdatedAt = now
                    }
                ]
            });
            added = true;
        }

        if (!idSet.Contains(q3Id))
        {
            db.IBCDQuestions.Add(new IBCDQuestion
            {
                Id = q3Id,
                FormTemplateId = templateId,
                Label = "Rincian Kesiapan Implementasi",
                Type = IBCDQuestionType.Group,
                OrderIndex = 3,
                IsRequired = false,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            added = true;
        }

        IBCDQuestion[] subQuestions =
        [
            new()
            {
                Id = q3aId,
                FormTemplateId = templateId,
                ParentQuestionId = q3Id,
                Label = "Ketersediaan data dan sumber integrasi saat ini",
                Type = IBCDQuestionType.LongText,
                OrderIndex = 1,
                IsRequired = true,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = q3bId,
                FormTemplateId = templateId,
                ParentQuestionId = q3Id,
                Label = "Unit kerja / fungsi lain yang terdampak",
                Type = IBCDQuestionType.LongText,
                OrderIndex = 2,
                IsRequired = false,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new()
            {
                Id = q3cId,
                FormTemplateId = templateId,
                ParentQuestionId = q3Id,
                Label = "Risiko utama jika implementasi tertunda",
                Type = IBCDQuestionType.LongText,
                OrderIndex = 3,
                IsRequired = false,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            }
        ];

        foreach (var sub in subQuestions)
        {
            if (idSet.Contains(sub.Id))
            {
                continue;
            }

            db.IBCDQuestions.Add(sub);
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(ct);
        }
    }
}
