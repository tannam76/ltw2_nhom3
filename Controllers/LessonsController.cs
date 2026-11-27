using CourseManagement.Data;
using CourseManagement.DTOs.Lesson;
using CourseManagement.DTOs.LessonQuestion;
using CourseManagement.Extensions;
using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LessonsController(
    AppDbContext db,
    ILessonQuestionGeneratorService questionGenerator) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<LessonDto>>> GetByCourse([FromQuery] int courseId, CancellationToken cancellationToken)
    {
        if (courseId <= 0)
            return BadRequest(new { message = "courseId là bắt buộc." });

        var course = await db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == courseId, cancellationToken);
        if (course is null) return NotFound(new { message = "Khóa học không tồn tại." });

        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || (userId > 0 && course.InstructorId == userId);
        var isEnrolled = userId > 0 && await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == courseId, cancellationToken);
        var hasFullAccess = isOwnerOrAdmin || isEnrolled;

        var lessons = await db.Lessons
            .AsNoTracking()
            .Include(l => l.Resources)
            .Where(l => l.CourseId == courseId && (l.IsPublished || isOwnerOrAdmin))
            .OrderBy(l => l.Order)
            .ToListAsync(cancellationToken);

        var lessonIds = lessons.Select(l => l.Id).ToList();
        var questionCounts = await db.LessonQuestions
            .AsNoTracking()
            .Where(q => lessonIds.Contains(q.LessonId))
            .GroupBy(q => q.LessonId)
            .Select(g => new { LessonId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.LessonId, x => x.Count, cancellationToken);

        var result = lessons.Select(l =>
        {
            var canViewContent = hasFullAccess || l.IsFreePreview;
            return new LessonDto
            {
                Id = l.Id,
                CourseId = l.CourseId,
                SectionId = l.SectionId,
                Title = l.Title,
                Content = canViewContent ? l.Content : null,
                VideoUrl = canViewContent ? l.VideoUrl : null,
                DurationSeconds = l.DurationSeconds,
                Order = l.Order,
                IsFreePreview = l.IsFreePreview,
                IsPublished = l.IsPublished,
                QuestionCount = questionCounts.GetValueOrDefault(l.Id, 0),
                Resources = canViewContent
                    ? l.Resources.Select(r => new LessonResourceDto
                    {
                        Id = r.Id,
                        LessonId = r.LessonId,
                        StoredFileId = r.StoredFileId,
                        Title = r.Title,
                        FileUrl = r.FileUrl,
                        FileType = r.FileType,
                        FileSizeBytes = r.FileSizeBytes
                    }).ToList()
                    : []
            };
        }).ToList();

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LessonDto>> GetById(int id, [FromQuery] bool includeQuestions = false, CancellationToken cancellationToken = default)
    {
        var lesson = await db.Lessons
            .AsNoTracking()
            .Include(l => l.Course)
            .Include(l => l.Resources)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (lesson is null) return NotFound(new { message = "Bài học không tồn tại." });

        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || (userId > 0 && lesson.Course.InstructorId == userId);
        var isEnrolled = userId > 0 && await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId, cancellationToken);

        if (!isOwnerOrAdmin && !isEnrolled && !lesson.IsFreePreview)
            return Forbid();

        var questionCount = await db.LessonQuestions.CountAsync(q => q.LessonId == id, cancellationToken);
        List<LessonQuestionDto>? questions = null;

        if (includeQuestions)
        {
            questions = await db.LessonQuestions
                .AsNoTracking()
                .Where(q => q.LessonId == id)
                .OrderBy(q => q.Order)
                .Include(q => q.Creator)
                .Include(q => q.Options)
                .Select(q => new LessonQuestionDto
                {
                    Id = q.Id,
                    LessonId = q.LessonId,
                    CreatorId = q.CreatorId,
                    CreatorName = q.Creator.FullName,
                    QuestionText = q.QuestionText,
                    Type = q.Type.ToString(),
                    Order = q.Order,
                    CreatedAt = q.CreatedAt,
                    AnswerCount = db.LessonQuestionAnswers.Count(a => a.LessonQuestionId == q.Id),
                    Options = q.Options.OrderBy(o => o.Order).Select(o => new LessonQuestionOptionDto
                    {
                        Id = o.Id,
                        Text = o.Text,
                        IsCorrect = isOwnerOrAdmin ? o.IsCorrect : null,
                        Order = o.Order
                    }).ToList()
                })
                .ToListAsync(cancellationToken);
        }

        return Ok(new LessonDto
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            SectionId = lesson.SectionId,
            Title = lesson.Title,
            Content = lesson.Content,
            VideoUrl = lesson.VideoUrl,
            DurationSeconds = lesson.DurationSeconds,
            Order = lesson.Order,
            IsFreePreview = lesson.IsFreePreview,
            IsPublished = lesson.IsPublished,
            QuestionCount = questionCount,
            Resources = lesson.Resources.Select(r => new LessonResourceDto
            {
                Id = r.Id,
                LessonId = r.LessonId,
                StoredFileId = r.StoredFileId,
                Title = r.Title,
                FileUrl = r.FileUrl,
                FileType = r.FileType,
                FileSizeBytes = r.FileSizeBytes
            }).ToList(),
            Questions = questions
        });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost]
    public async Task<ActionResult<LessonDto>> Create([FromBody] CreateLessonDto dto, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([dto.CourseId], cancellationToken);
        if (course is null)
            return BadRequest(new { message = "Khóa học không tồn tại." });

        var currentUserId = User.GetUserId();
        if (!User.IsAdmin() && course.InstructorId != currentUserId)
            return Forbid();

        if (dto.SectionId.HasValue)
        {
            var sectionExists = await db.CourseSections.AnyAsync(s => s.Id == dto.SectionId.Value && s.CourseId == dto.CourseId, cancellationToken);
            if (!sectionExists)
                return BadRequest(new { message = "Chương học không thuộc khóa học này." });
        }

        int nextOrder = dto.Order > 0
            ? dto.Order
            : (await db.Lessons.Where(l => l.CourseId == dto.CourseId).MaxAsync(l => (int?)l.Order, cancellationToken) ?? 0) + 1;

        var lesson = new Lesson
        {
            CourseId = dto.CourseId,
            SectionId = dto.SectionId,
            Title = dto.Title.Trim(),
            Content = dto.Content,
            VideoUrl = dto.VideoUrl?.Trim(),
            DurationSeconds = dto.DurationSeconds,
            Order = nextOrder,
            IsFreePreview = dto.IsFreePreview,
            IsPublished = dto.IsPublished,
            CreatedAt = DateTime.UtcNow
        };

        db.Lessons.Add(lesson);
        await db.SaveChangesAsync(cancellationToken);

        await RecalculateCourseDurationAsync(dto.CourseId, cancellationToken);

        List<LessonQuestionDto> generatedDtos = [];
        if (dto.AutoGenerateQuestions && !string.IsNullOrWhiteSpace(dto.Content))
        {
            int creatorId = dto.CreatorId ?? course.InstructorId;
            var generatedQuestions = questionGenerator.GenerateQuestionsFromContent(
                lesson.Id, lesson.Title, dto.Content, creatorId, dto.AutoQuestionCount, dto.AutoQuestionType);

            if (generatedQuestions.Count > 0)
            {
                db.LessonQuestions.AddRange(generatedQuestions);
                await db.SaveChangesAsync(cancellationToken);

                var creator = await db.Users.FindAsync([creatorId], cancellationToken);
                var creatorName = creator?.FullName ?? "Giảng viên";
                generatedDtos = generatedQuestions.Select(q => new LessonQuestionDto
                {
                    Id = q.Id,
                    LessonId = q.LessonId,
                    CreatorId = q.CreatorId,
                    CreatorName = creatorName,
                    QuestionText = q.QuestionText,
                    Type = q.Type.ToString(),
                    Order = q.Order,
                    CreatedAt = q.CreatedAt,
                    AnswerCount = 0,
                    Options = q.Options.Select(o => new LessonQuestionOptionDto
                    {
                        Id = o.Id,
                        Text = o.Text,
                        IsCorrect = o.IsCorrect,
                        Order = o.Order
                    }).ToList()
                }).ToList();
            }
        }

        return CreatedAtAction(nameof(GetById), new { id = lesson.Id }, new LessonDto
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            SectionId = lesson.SectionId,
            Title = lesson.Title,
            Content = lesson.Content,
            VideoUrl = lesson.VideoUrl,
            DurationSeconds = lesson.DurationSeconds,
            Order = lesson.Order,
            IsFreePreview = lesson.IsFreePreview,
            IsPublished = lesson.IsPublished,
            QuestionCount = generatedDtos.Count,
            Questions = generatedDtos.Count > 0 ? generatedDtos : null
        });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<LessonDto>> Update(int id, [FromBody] UpdateLessonDto dto, CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (lesson is null) return NotFound();

        if (!User.IsAdmin() && lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        lesson.SectionId = dto.SectionId;
        lesson.Title = dto.Title.Trim();
        lesson.Content = dto.Content;
        lesson.VideoUrl = dto.VideoUrl?.Trim();
        lesson.DurationSeconds = dto.DurationSeconds;
        lesson.Order = dto.Order;
        lesson.IsFreePreview = dto.IsFreePreview;
        lesson.IsPublished = dto.IsPublished;

        await db.SaveChangesAsync(cancellationToken);
        await RecalculateCourseDurationAsync(lesson.CourseId, cancellationToken);

        var questionCount = await db.LessonQuestions.CountAsync(q => q.LessonId == id, cancellationToken);

        return Ok(new LessonDto
        {
            Id = lesson.Id,
            CourseId = lesson.CourseId,
            SectionId = lesson.SectionId,
            Title = lesson.Title,
            Content = lesson.Content,
            VideoUrl = lesson.VideoUrl,
            DurationSeconds = lesson.DurationSeconds,
            Order = lesson.Order,
            IsFreePreview = lesson.IsFreePreview,
            IsPublished = lesson.IsPublished,
            QuestionCount = questionCount
        });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPut("reorder")]
    public async Task<IActionResult> Reorder([FromBody] ReorderLessonsDto dto, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([dto.CourseId], cancellationToken);
        if (course is null) return NotFound();

        if (!User.IsAdmin() && course.InstructorId != User.GetUserId())
            return Forbid();

        var lessons = await db.Lessons.Where(l => l.CourseId == dto.CourseId).ToListAsync(cancellationToken);
        for (int i = 0; i < dto.LessonIds.Count; i++)
        {
            var lesson = lessons.FirstOrDefault(l => l.Id == dto.LessonIds[i]);
            if (lesson is not null) lesson.Order = i + 1;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã cập nhật thứ tự bài học." });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost("{id:int}/resources")]
    public async Task<ActionResult<LessonResourceDto>> AddResource(int id, [FromBody] CreateLessonResourceDto dto, CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (lesson is null) return NotFound();

        if (!User.IsAdmin() && lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        var resource = new LessonResource
        {
            LessonId = id,
            StoredFileId = dto.StoredFileId,
            Title = dto.Title.Trim(),
            FileUrl = dto.FileUrl.Trim(),
            FileType = dto.FileType.Trim(),
            FileSizeBytes = dto.FileSizeBytes,
            CreatedAt = DateTime.UtcNow
        };

        db.LessonResources.Add(resource);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new LessonResourceDto
        {
            Id = resource.Id,
            LessonId = resource.LessonId,
            StoredFileId = resource.StoredFileId,
            Title = resource.Title,
            FileUrl = resource.FileUrl,
            FileType = resource.FileType,
            FileSizeBytes = resource.FileSizeBytes
        });
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpDelete("resources/{resourceId:int}")]
    public async Task<IActionResult> DeleteResource(int resourceId, CancellationToken cancellationToken)
    {
        var resource = await db.LessonResources
            .Include(r => r.Lesson).ThenInclude(l => l.Course)
            .FirstOrDefaultAsync(r => r.Id == resourceId, cancellationToken);

        if (resource is null) return NotFound();
        if (!User.IsAdmin() && resource.Lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        db.LessonResources.Remove(resource);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost("{id:int}/auto-generate-questions")]
    public async Task<ActionResult<List<LessonQuestionDto>>> AutoGenerateQuestions(
        int id,
        [FromBody] AutoGenerateQuestionsRequestDto dto,
        CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (lesson is null) return NotFound(new { message = "Bài học không tồn tại." });

        if (!User.IsAdmin() && lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        if (string.IsNullOrWhiteSpace(lesson.Content))
            return BadRequest(new { message = "Bài học này chưa có nội dung để tạo câu hỏi tự động." });

        int creatorId = dto.CreatorId ?? lesson.Course.InstructorId;
        var creator = await db.Users.FindAsync([creatorId], cancellationToken);
        var creatorName = creator?.FullName ?? "Giảng viên";

        var generatedQuestions = questionGenerator.GenerateQuestionsFromContent(
            lesson.Id, lesson.Title, lesson.Content, creatorId, dto.Count, dto.Type);

        if (generatedQuestions.Count == 0)
            return BadRequest(new { message = "Không thể trích xuất câu hỏi từ nội dung được cung cấp." });

        if (dto.SaveToLesson)
        {
            int maxOrder = await db.LessonQuestions.Where(q => q.LessonId == id).MaxAsync(q => (int?)q.Order, cancellationToken) ?? 0;
            foreach (var q in generatedQuestions)
            {
                q.Order = ++maxOrder;
            }
            db.LessonQuestions.AddRange(generatedQuestions);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Ok(generatedQuestions.Select(q => new LessonQuestionDto
        {
            Id = q.Id,
            LessonId = q.LessonId,
            CreatorId = q.CreatorId,
            CreatorName = creatorName,
            QuestionText = q.QuestionText,
            Type = q.Type.ToString(),
            Order = q.Order,
            CreatedAt = q.CreatedAt,
            AnswerCount = 0,
            Options = q.Options.Select(o => new LessonQuestionOptionDto
            {
                Id = o.Id,
                Text = o.Text,
                IsCorrect = o.IsCorrect,
                Order = o.Order
            }).ToList()
        }).ToList());
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpPost("preview-questions")]
    public ActionResult<List<LessonQuestionDto>> PreviewQuestions([FromBody] PreviewQuestionsRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Content))
            return BadRequest(new { message = "Nội dung bài học không được để trống." });

        var generatedQuestions = questionGenerator.GenerateQuestionsFromContent(
            0, string.IsNullOrWhiteSpace(dto.Title) ? "Bài học" : dto.Title, dto.Content, 0, dto.Count, dto.Type);

        return Ok(generatedQuestions.Select(q => new LessonQuestionDto
        {
            Id = 0,
            LessonId = 0,
            CreatorId = 0,
            CreatorName = "Hệ thống gợi ý",
            QuestionText = q.QuestionText,
            Type = q.Type.ToString(),
            Order = q.Order,
            CreatedAt = q.CreatedAt,
            AnswerCount = 0,
            Options = q.Options.Select(o => new LessonQuestionOptionDto
            {
                Id = 0,
                Text = o.Text,
                IsCorrect = o.IsCorrect,
                Order = o.Order
            }).ToList()
        }).ToList());
    }

    [Authorize]
    [HttpGet("{id:int}/questions")]
    public async Task<ActionResult<List<LessonQuestionDto>>> GetLessonQuestions(int id, CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (lesson is null) return NotFound(new { message = "Bài học không tồn tại." });

        var userId = User.GetUserId();
        var isOwnerOrAdmin = User.IsAdmin() || lesson.Course.InstructorId == userId;
        var isEnrolled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == lesson.CourseId, cancellationToken);
        if (!isOwnerOrAdmin && !isEnrolled && !lesson.IsFreePreview)
            return Forbid();

        var questions = await db.LessonQuestions
            .AsNoTracking()
            .Where(q => q.LessonId == id)
            .OrderBy(q => q.Order)
            .Include(q => q.Creator)
            .Include(q => q.Options)
            .Select(q => new LessonQuestionDto
            {
                Id = q.Id,
                LessonId = q.LessonId,
                CreatorId = q.CreatorId,
                CreatorName = q.Creator.FullName,
                QuestionText = q.QuestionText,
                Type = q.Type.ToString(),
                Order = q.Order,
                CreatedAt = q.CreatedAt,
                AnswerCount = db.LessonQuestionAnswers.Count(a => a.LessonQuestionId == q.Id),
                Options = q.Options.OrderBy(o => o.Order).Select(o => new LessonQuestionOptionDto
                {
                    Id = o.Id,
                    Text = o.Text,
                    IsCorrect = isOwnerOrAdmin ? o.IsCorrect : null,
                    Order = o.Order
                }).ToList()
            })
            .ToListAsync(cancellationToken);

        return Ok(questions);
    }

    [Authorize(Roles = "Instructor,Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var lesson = await db.Lessons.Include(l => l.Course).FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (lesson is null) return NotFound();

        if (!User.IsAdmin() && lesson.Course.InstructorId != User.GetUserId())
            return Forbid();

        var courseId = lesson.CourseId;
        db.Lessons.Remove(lesson);
        await db.SaveChangesAsync(cancellationToken);
        await RecalculateCourseDurationAsync(courseId, cancellationToken);

        return NoContent();
    }

    private async Task RecalculateCourseDurationAsync(int courseId, CancellationToken ct)
    {
        var course = await db.Courses.FindAsync([courseId], ct);
        if (course is null) return;
        var totalSeconds = await db.Lessons.Where(l => l.CourseId == courseId).SumAsync(l => l.DurationSeconds, ct);
        course.TotalDurationMinutes = Math.Max(1, (int)Math.Ceiling(totalSeconds / 60.0));
        await db.SaveChangesAsync(ct);
    }
}

public class ReorderLessonsDto
{
    public int CourseId { get; set; }
    public List<int> LessonIds { get; set; } = [];
}
