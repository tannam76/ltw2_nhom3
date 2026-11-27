using CourseManagement.Data;
using CourseManagement.Extensions;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CertificatesController(AppDbContext db, ICertificateService certificateService) : ControllerBase
{
    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyCertificates(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var certs = await db.Certificates
            .AsNoTracking()
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.IssuedAt)
            .Select(c => new
            {
                c.Id,
                c.CourseId,
                c.CertificateCode,
                c.StudentName,
                c.CourseTitle,
                c.InstructorName,
                c.IssuedAt,
                c.IsRevoked,
                c.RevokedReason
            })
            .ToListAsync(cancellationToken);

        return Ok(certs);
    }

    [Authorize]
    [HttpPost("issue/{courseId:int}")]
    public async Task<IActionResult> Issue(int courseId, CancellationToken cancellationToken)
    {
        var cert = await certificateService.IssueCertificateAsync(User.GetUserId(), courseId, cancellationToken);
        return Ok(new
        {
            cert.Id,
            cert.CourseId,
            cert.CertificateCode,
            cert.StudentName,
            cert.CourseTitle,
            cert.InstructorName,
            cert.IssuedAt,
            cert.IsRevoked
        });
    }

    [Authorize]
    [HttpGet("{code}/download")]
    public async Task<IActionResult> DownloadPdf(string code, CancellationToken cancellationToken)
    {
        var cert = await db.Certificates
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CertificateCode == code, cancellationToken);

        if (cert is null) return NotFound(new { message = "Không tìm thấy chứng chỉ." });
        if (!User.IsAdmin() && cert.UserId != User.GetUserId()) return Forbid();
        if (cert.IsRevoked) return BadRequest(new { message = "Chứng chỉ đã bị thu hồi." });

        var pdfBytes = certificateService.GenerateCertificatePdf(cert);
        return File(pdfBytes, "application/pdf", $"ChungChi-{cert.CertificateCode}.pdf");
    }

    [AllowAnonymous]
    [HttpGet("verify/{code}")]
    public async Task<IActionResult> VerifyPublic(string code, CancellationToken cancellationToken)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var cert = await db.Certificates
            .AsNoTracking()
            .Include(c => c.Course)
            .FirstOrDefaultAsync(c => c.CertificateCode == normalized, cancellationToken);

        if (cert is null)
            return NotFound(new { valid = false, message = "Không tìm thấy chứng chỉ với mã xác minh này." });

        return Ok(new
        {
            valid = !cert.IsRevoked,
            cert.CertificateCode,
            cert.StudentName,
            cert.CourseTitle,
            cert.InstructorName,
            cert.IssuedAt,
            cert.IsRevoked,
            cert.RevokedReason,
            courseSlug = cert.Course?.Slug
        });
    }
}
