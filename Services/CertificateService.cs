using CourseManagement.Data;
using CourseManagement.Exceptions;
using CourseManagement.Models;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CourseManagement.Services;

public interface ICertificateService
{
    Task<Certificate> IssueCertificateAsync(int userId, int courseId, CancellationToken cancellationToken = default);
    byte[] GenerateCertificatePdf(Certificate certificate);
}

public class CertificateService(
    AppDbContext db,
    INotificationService notifications,
    IAuditService audit) : ICertificateService
{
    static CertificateService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<Certificate> IssueCertificateAsync(int userId, int courseId, CancellationToken cancellationToken = default)
    {
        var existing = await db.Certificates
            .FirstOrDefaultAsync(c => c.UserId == userId && c.CourseId == courseId, cancellationToken);
        if (existing is not null)
        {
            if (existing.IsRevoked)
                throw new ForbiddenException("Chứng chỉ này đã bị thu hồi bởi quản trị viên.");
            return existing;
        }

        var enrollment = await db.Enrollments
            .Include(e => e.User)
            .Include(e => e.Course).ThenInclude(c => c.Instructor)
            .FirstOrDefaultAsync(e => e.UserId == userId && e.CourseId == courseId, cancellationToken);

        if (enrollment is null)
            throw new ForbiddenException("Bạn chưa đăng ký khóa học này.");

        var publishedLessonIds = await db.Lessons
            .Where(l => l.CourseId == courseId && l.IsPublished)
            .Select(l => l.Id)
            .ToListAsync(cancellationToken);

        if (publishedLessonIds.Count > 0)
        {
            var completedCount = await db.LessonProgresses
                .CountAsync(lp => lp.UserId == userId && lp.IsCompleted && publishedLessonIds.Contains(lp.LessonId), cancellationToken);

            var minPercentSetting = await db.SystemSettings
                .Where(s => s.Key == "CertificateMinProgressPercent")
                .Select(s => s.Value)
                .FirstOrDefaultAsync(cancellationToken);
            var minPercent = decimal.TryParse(minPercentSetting, out var parsed) ? parsed : 100m;

            var actualPercent = Math.Round((decimal)completedCount / publishedLessonIds.Count * 100m, 2);
            if (actualPercent < minPercent)
            {
                throw new BadRequestException(
                    $"Bạn cần hoàn thành tối thiểu {minPercent:0}% bài học (hiện tại: {actualPercent:0}%) để nhận chứng chỉ.");
            }
        }

        // If the course has published quizzes, require at least 1 passed attempt per quiz
        var publishedQuizIds = await db.Quizzes
            .Where(q => q.CourseId == courseId && q.IsPublished)
            .Select(q => q.Id)
            .ToListAsync(cancellationToken);

        if (publishedQuizIds.Count > 0)
        {
            var passedQuizIds = await db.QuizAttempts
                .Where(a => a.UserId == userId && publishedQuizIds.Contains(a.QuizId) && a.Passed)
                .Select(a => a.QuizId)
                .Distinct()
                .ToListAsync(cancellationToken);

            if (passedQuizIds.Count < publishedQuizIds.Count)
            {
                throw new BadRequestException(
                    "Bạn cần hoàn thành đạt yêu cầu tất cả bài kiểm tra trắc nghiệm trong khóa học trước khi nhận chứng chỉ.");
            }
        }

        var code = $"CERT-{DateTime.UtcNow:yyyy}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var certificate = new Certificate
        {
            UserId = userId,
            CourseId = courseId,
            EnrollmentId = enrollment.Id,
            CertificateCode = code,
            StudentName = enrollment.User.FullName,
            CourseTitle = enrollment.Course.Title,
            InstructorName = enrollment.Course.Instructor.FullName,
            IssuedAt = DateTime.UtcNow
        };

        if (enrollment.CompletedAt is null)
        {
            enrollment.CompletedAt = DateTime.UtcNow;
            enrollment.ProgressPercent = 100m;
        }

        db.Certificates.Add(certificate);
        await db.SaveChangesAsync(cancellationToken);

        await notifications.NotifyAsync(
            userId,
            "Chứng chỉ hoàn thành khóa học",
            $"Chúc mừng! Chứng chỉ mã {code} cho khóa học '{enrollment.Course.Title}' đã được cấp.",
            "Certificate",
            "/student/certificates",
            cancellationToken);

        await audit.LogAsync(
            "IssueCertificate",
            "Certificate",
            certificate.Id.ToString(),
            $"Cấp chứng chỉ {code} cho học viên {enrollment.User.Email} - khóa học {enrollment.Course.Title}",
            userId,
            enrollment.User.Email,
            cancellationToken: cancellationToken);

        return certificate;
    }

    public byte[] GenerateCertificatePdf(Certificate certificate)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.PageColor(Colors.White);

                page.Content().Border(4).BorderColor("#1E3A8A").Padding(10)
                    .Border(1.5f).BorderColor("#7C3AED").Padding(32)
                    .Column(col =>
                    {
                        col.Spacing(14);

                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Text("EDUPRO ACADEMY — COURSEMANAGEMENT LMS")
                                .FontSize(13).Bold().FontColor("#1E3A8A").LetterSpacing(0.08f);
                            row.ConstantItem(220).AlignRight().Text($"Mã xác minh: {certificate.CertificateCode}")
                                .FontSize(10).SemiBold().FontColor("#475569");
                        });

                        col.Item().PaddingTop(14).AlignCenter().Text("CHỨNG NHẬN HOÀN THÀNH KHÓA HỌC")
                            .FontSize(28).ExtraBold().FontColor("#1E3A8A");

                        col.Item().AlignCenter().Text("CERTIFICATE OF COMPLETION")
                            .FontSize(12).SemiBold().FontColor("#7C3AED").LetterSpacing(0.15f);

                        col.Item().PaddingTop(10).AlignCenter().Text("Trân trọng chứng nhận học viên")
                            .FontSize(14).FontColor("#475569");

                        col.Item().AlignCenter().Text(certificate.StudentName.ToUpperInvariant())
                            .FontSize(26).Bold().FontColor("#0F172A");

                        col.Item().AlignCenter().Text("Đã hoàn thành xuất sắc toàn bộ nội dung và bài kiểm tra của khóa học:")
                            .FontSize(13).FontColor("#475569");

                        col.Item().PaddingHorizontal(40).AlignCenter().Text(certificate.CourseTitle)
                            .FontSize(20).Bold().FontColor("#1E40AF");

                        col.Item().PaddingTop(28).Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text("Giảng viên phụ trách").FontSize(11).FontColor("#64748B");
                                left.Item().PaddingTop(6).Text(certificate.InstructorName).FontSize(15).Bold().FontColor("#0F172A");
                                left.Item().PaddingTop(4).LineHorizontal(1).LineColor("#CBD5E1");
                            });

                            row.ConstantItem(60);

                            row.RelativeItem().AlignRight().Column(right =>
                            {
                                right.Item().AlignRight().Text("Ngày cấp chứng chỉ").FontSize(11).FontColor("#64748B");
                                right.Item().AlignRight().PaddingTop(6).Text($"{certificate.IssuedAt:dd/MM/yyyy}").FontSize(15).Bold().FontColor("#0F172A");
                                right.Item().PaddingTop(4).LineHorizontal(1).LineColor("#CBD5E1");
                            });
                        });

                        col.Item().PaddingTop(14).AlignCenter().Text(
                            $"Xác minh tính hợp lệ trực tuyến tại: /verify-certificate/{certificate.CertificateCode}")
                            .FontSize(10).FontColor("#64748B");
                    });
            });
        });

        return document.GeneratePdf();
    }
}
