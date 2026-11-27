using CourseManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<CourseSection> CourseSections { get; set; }
    public DbSet<Lesson> Lessons { get; set; }
    public DbSet<LessonResource> LessonResources { get; set; }

    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<LessonProgress> LessonProgresses { get; set; }

    public DbSet<Quiz> Quizzes { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<QuestionOption> QuestionOptions { get; set; }
    public DbSet<QuizAttempt> QuizAttempts { get; set; }
    public DbSet<QuizAnswer> QuizAnswers { get; set; }

    public DbSet<Review> Reviews { get; set; }
    public DbSet<Wishlist> Wishlists { get; set; }
    public DbSet<Cart> Carts { get; set; }
    public DbSet<CartItem> CartItems { get; set; }
    public DbSet<Coupon> Coupons { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Payment> Payments { get; set; }

    public DbSet<Certificate> Certificates { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<SystemSetting> SystemSettings { get; set; }

    public DbSet<StoredFile> StoredFiles { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<LessonQuestion> LessonQuestions { get; set; }
    public DbSet<LessonQuestionOption> LessonQuestionOptions { get; set; }
    public DbSet<LessonQuestionAnswer> LessonQuestionAnswers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(200);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
            entity.Property(u => u.PasswordHash).IsRequired();
            entity.Property(u => u.Role).IsRequired().HasMaxLength(50).HasDefaultValue("Student");
            entity.Property(u => u.AvatarUrl).HasMaxLength(500);
            entity.Property(u => u.Headline).HasMaxLength(200);
            entity.Property(u => u.Bio).HasMaxLength(2000);
            entity.Property(u => u.PhoneNumber).HasMaxLength(30);
            entity.Property(u => u.PasswordResetTokenHash).HasMaxLength(256);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasIndex(u => u.Role);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Name).IsRequired().HasMaxLength(50);
            entity.Property(r => r.Description).HasMaxLength(500);
            entity.HasIndex(r => r.Name).IsUnique();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(ur => new { ur.UserId, ur.RoleId });
            entity.HasOne(ur => ur.User)
                .WithMany(u => u.UserRoles)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ur => ur.Role)
                .WithMany(r => r.UserRoles)
                .HasForeignKey(ur => ur.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("RefreshTokens");
            entity.HasKey(rt => rt.Id);
            entity.Property(rt => rt.TokenHash).IsRequired().HasMaxLength(256);
            entity.Property(rt => rt.JwtId).IsRequired().HasMaxLength(100);
            entity.Property(rt => rt.ReplacedByTokenHash).HasMaxLength(256);
            entity.Property(rt => rt.CreatedByIp).HasMaxLength(100);
            entity.Property(rt => rt.RevokedReason).HasMaxLength(250);
            entity.HasIndex(rt => rt.TokenHash).IsUnique();
            entity.HasIndex(rt => new { rt.UserId, rt.ExpiresAt });
            entity.HasOne(rt => rt.User)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Slug).IsRequired().HasMaxLength(220);
            entity.Property(c => c.Description).HasMaxLength(1000);
            entity.Property(c => c.Icon).HasMaxLength(100);
            entity.HasIndex(c => c.Name).IsUnique();
            entity.HasIndex(c => c.Slug).IsUnique();
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Title).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Slug).IsRequired().HasMaxLength(240);
            entity.Property(c => c.ShortDescription).HasMaxLength(500);
            entity.Property(c => c.Description).IsRequired().HasMaxLength(4000);
            entity.Property(c => c.ThumbnailUrl).HasMaxLength(500);
            entity.Property(c => c.PreviewVideoUrl).HasMaxLength(500);
            entity.Property(c => c.Language).HasMaxLength(50).HasDefaultValue("Tiếng Việt");
            entity.Property(c => c.Requirements).HasMaxLength(2000);
            entity.Property(c => c.LearningObjectives).HasMaxLength(2000);
            entity.Property(c => c.RejectionReason).HasMaxLength(1000);
            entity.Property(c => c.Price).HasColumnType("decimal(18,2)");
            entity.Property(c => c.DiscountPrice).HasColumnType("decimal(18,2)");
            entity.Property(c => c.AverageRating).HasColumnType("decimal(3,2)");
            entity.Property(c => c.Status).HasConversion<int>();
            entity.Property(c => c.Level).HasConversion<int>();
            entity.HasIndex(c => c.Slug).IsUnique();
            entity.HasIndex(c => new { c.Status, c.CategoryId });
            entity.HasIndex(c => c.InstructorId);
            entity.HasOne(c => c.Instructor)
                .WithMany(u => u.CoursesTeaching)
                .HasForeignKey(c => c.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.Category)
                .WithMany(cat => cat.Courses)
                .HasForeignKey(c => c.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CourseSection>(entity =>
        {
            entity.ToTable("CourseSections");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Title).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Description).HasMaxLength(1000);
            entity.HasIndex(s => new { s.CourseId, s.Order });
            entity.HasOne(s => s.Course)
                .WithMany(c => c.Sections)
                .HasForeignKey(s => s.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Lesson>(entity =>
        {
            entity.ToTable("Lessons");
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Title).IsRequired().HasMaxLength(200);
            entity.Property(l => l.VideoUrl).HasMaxLength(500);
            entity.HasIndex(l => new { l.CourseId, l.Order });
            entity.HasIndex(l => new { l.SectionId, l.Order });
            entity.HasOne(l => l.Course)
                .WithMany(c => c.Lessons)
                .HasForeignKey(l => l.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(l => l.Section)
                .WithMany(s => s.Lessons)
                .HasForeignKey(l => l.SectionId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<LessonResource>(entity =>
        {
            entity.ToTable("LessonResources");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Title).IsRequired().HasMaxLength(200);
            entity.Property(r => r.FileUrl).IsRequired().HasMaxLength(500);
            entity.Property(r => r.FileType).IsRequired().HasMaxLength(50);
            entity.HasOne(r => r.Lesson)
                .WithMany(l => l.Resources)
                .HasForeignKey(r => r.LessonId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.StoredFile)
                .WithMany()
                .HasForeignKey(r => r.StoredFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.ToTable("Enrollments");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ProgressPercent).HasColumnType("decimal(5,2)");
            entity.HasIndex(e => new { e.UserId, e.CourseId }).IsUnique();
            entity.HasOne(e => e.User)
                .WithMany(u => u.Enrollments)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Order)
                .WithMany()
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<LessonProgress>(entity =>
        {
            entity.ToTable("LessonProgresses");
            entity.HasKey(lp => lp.Id);
            entity.HasIndex(lp => new { lp.UserId, lp.LessonId }).IsUnique();
            entity.HasOne(lp => lp.User)
                .WithMany()
                .HasForeignKey(lp => lp.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(lp => lp.Lesson)
                .WithMany(l => l.Progresses)
                .HasForeignKey(lp => lp.LessonId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Quiz>(entity =>
        {
            entity.ToTable("Quizzes");
            entity.HasKey(q => q.Id);
            entity.Property(q => q.Title).IsRequired().HasMaxLength(200);
            entity.Property(q => q.Description).HasMaxLength(1000);
            entity.HasOne(q => q.Course)
                .WithMany(c => c.Quizzes)
                .HasForeignKey(q => q.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(q => q.Lesson)
                .WithMany(l => l.Quizzes)
                .HasForeignKey(q => q.LessonId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Question>(entity =>
        {
            entity.ToTable("Questions");
            entity.HasKey(q => q.Id);
            entity.Property(q => q.Text).IsRequired().HasMaxLength(2000);
            entity.Property(q => q.Explanation).HasMaxLength(2000);
            entity.HasIndex(q => q.QuizId);
            entity.HasIndex(q => q.CourseId);
            entity.HasOne(q => q.Quiz)
                .WithMany(qz => qz.Questions)
                .HasForeignKey(q => q.QuizId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(q => q.Course)
                .WithMany()
                .HasForeignKey(q => q.CourseId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(q => q.Lesson)
                .WithMany()
                .HasForeignKey(q => q.LessonId)
                .OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(q => q.Instructor)
                .WithMany()
                .HasForeignKey(q => q.InstructorId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<QuestionOption>(entity =>
        {
            entity.ToTable("QuestionOptions");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Text).IsRequired().HasMaxLength(500);
            entity.HasIndex(o => new { o.QuestionId, o.Order });
            entity.HasOne(o => o.Question)
                .WithMany(q => q.Options)
                .HasForeignKey(o => o.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<QuizAttempt>(entity =>
        {
            entity.ToTable("QuizAttempts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Score).HasColumnType("decimal(5,2)");
            entity.HasIndex(a => new { a.UserId, a.QuizId });
            entity.HasOne(a => a.Quiz)
                .WithMany(q => q.Attempts)
                .HasForeignKey(a => a.QuizId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<QuizAnswer>(entity =>
        {
            entity.ToTable("QuizAnswers");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.SelectedOptionIds).HasMaxLength(500);
            entity.Property(a => a.PointsEarned).HasColumnType("decimal(5,2)");
            entity.HasOne(a => a.QuizAttempt)
                .WithMany(at => at.Answers)
                .HasForeignKey(a => a.QuizAttemptId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Question)
                .WithMany()
                .HasForeignKey(a => a.QuestionId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Comment).HasMaxLength(2000);
            entity.HasIndex(r => new { r.UserId, r.CourseId }).IsUnique();
            entity.HasOne(r => r.User)
                .WithMany(u => u.Reviews)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.Course)
                .WithMany(c => c.Reviews)
                .HasForeignKey(r => r.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Wishlist>(entity =>
        {
            entity.ToTable("Wishlists");
            entity.HasKey(w => w.Id);
            entity.HasIndex(w => new { w.UserId, w.CourseId }).IsUnique();
            entity.HasOne(w => w.User)
                .WithMany(u => u.Wishlists)
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(w => w.Course)
                .WithMany(c => c.Wishlists)
                .HasForeignKey(w => w.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Cart>(entity =>
        {
            entity.ToTable("Carts");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.CouponCode).HasMaxLength(50);
            entity.HasIndex(c => c.UserId).IsUnique();
            entity.HasOne(c => c.User)
                .WithOne(u => u.Cart)
                .HasForeignKey<Cart>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CartItem>(entity =>
        {
            entity.ToTable("CartItems");
            entity.HasKey(ci => ci.Id);
            entity.HasIndex(ci => new { ci.CartId, ci.CourseId }).IsUnique();
            entity.HasOne(ci => ci.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(ci => ci.CartId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ci => ci.Course)
                .WithMany()
                .HasForeignKey(ci => ci.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.ToTable("Coupons");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Code).IsRequired().HasMaxLength(50);
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.Property(c => c.DiscountType).HasConversion<int>();
            entity.Property(c => c.DiscountValue).HasColumnType("decimal(18,2)");
            entity.Property(c => c.MaxDiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(c => c.MinOrderAmount).HasColumnType("decimal(18,2)");
            entity.HasIndex(c => c.Code).IsUnique();
            entity.HasOne(c => c.Course)
                .WithMany()
                .HasForeignKey(c => c.CourseId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(o => o.Id);
            entity.Property(o => o.OrderCode).IsRequired().HasMaxLength(50);
            entity.Property(o => o.CouponCode).HasMaxLength(50);
            entity.Property(o => o.SubtotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(o => o.DiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(o => o.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(o => o.Status).HasConversion<int>();
            entity.HasIndex(o => o.OrderCode).IsUnique();
            entity.HasIndex(o => new { o.UserId, o.CreatedAt });
            entity.HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(o => o.Coupon)
                .WithMany()
                .HasForeignKey(o => o.CouponId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasKey(oi => oi.Id);
            entity.Property(oi => oi.CourseTitle).IsRequired().HasMaxLength(200);
            entity.Property(oi => oi.UnitPrice).HasColumnType("decimal(18,2)");
            entity.Property(oi => oi.DiscountAmount).HasColumnType("decimal(18,2)");
            entity.Property(oi => oi.FinalPrice).HasColumnType("decimal(18,2)");
            entity.HasOne(oi => oi.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(oi => oi.Course)
                .WithMany()
                .HasForeignKey(oi => oi.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.ToTable("Payments");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.TransactionCode).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Provider).IsRequired().HasMaxLength(50);
            entity.Property(p => p.Currency).IsRequired().HasMaxLength(10);
            entity.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            entity.Property(p => p.Status).HasConversion<int>();
            entity.Property(p => p.PaymentUrl).HasMaxLength(1000);
            entity.Property(p => p.Signature).HasMaxLength(500);
            entity.Property(p => p.IdempotencyKey).HasMaxLength(120);
            entity.HasIndex(p => p.TransactionCode).IsUnique();
            entity.HasIndex(p => p.IdempotencyKey).IsUnique().HasFilter("[IdempotencyKey] IS NOT NULL");
            entity.HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Certificate>(entity =>
        {
            entity.ToTable("Certificates");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.CertificateCode).IsRequired().HasMaxLength(60);
            entity.Property(c => c.StudentName).IsRequired().HasMaxLength(200);
            entity.Property(c => c.CourseTitle).IsRequired().HasMaxLength(200);
            entity.Property(c => c.InstructorName).IsRequired().HasMaxLength(200);
            entity.Property(c => c.RevokedReason).HasMaxLength(500);
            entity.HasIndex(c => c.CertificateCode).IsUnique();
            entity.HasIndex(c => new { c.UserId, c.CourseId }).IsUnique();
            entity.HasOne(c => c.User)
                .WithMany(u => u.Certificates)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.Course)
                .WithMany()
                .HasForeignKey(c => c.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.Enrollment)
                .WithMany()
                .HasForeignKey(c => c.EnrollmentId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).IsRequired().HasMaxLength(200);
            entity.Property(n => n.Message).IsRequired().HasMaxLength(1000);
            entity.Property(n => n.Type).IsRequired().HasMaxLength(50);
            entity.Property(n => n.LinkUrl).HasMaxLength(500);
            entity.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
            entity.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.UserEmail).HasMaxLength(200);
            entity.Property(a => a.Action).IsRequired().HasMaxLength(100);
            entity.Property(a => a.EntityName).IsRequired().HasMaxLength(100);
            entity.Property(a => a.EntityId).HasMaxLength(100);
            entity.Property(a => a.Details).HasMaxLength(4000);
            entity.Property(a => a.IpAddress).HasMaxLength(100);
            entity.Property(a => a.UserAgent).HasMaxLength(500);
            entity.HasIndex(a => a.CreatedAt);
            entity.HasIndex(a => new { a.EntityName, a.EntityId });
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.ToTable("SystemSettings");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Key).IsRequired().HasMaxLength(100);
            entity.Property(s => s.Value).IsRequired().HasMaxLength(4000);
            entity.Property(s => s.Group).IsRequired().HasMaxLength(50);
            entity.Property(s => s.Description).HasMaxLength(500);
            entity.Property(s => s.UpdatedBy).HasMaxLength(200);
            entity.HasIndex(s => s.Key).IsUnique();
        });

        modelBuilder.Entity<StoredFile>(entity =>
        {
            entity.ToTable("StoredFiles");
            entity.HasKey(file => file.Id);
            entity.Property(file => file.FileName).IsRequired().HasMaxLength(255);
            entity.Property(file => file.ContentType).IsRequired().HasMaxLength(100);
            entity.Property(file => file.Content).IsRequired();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(product => product.Id);
            entity.Property(product => product.Name).IsRequired().HasMaxLength(200);
            entity.Property(product => product.Description).HasMaxLength(1000);
            entity.Property(product => product.Price).HasColumnType("decimal(18,2)");
        });

        modelBuilder.Entity<LessonQuestion>(entity =>
        {
            entity.ToTable("LessonQuestions");
            entity.HasKey(question => question.Id);
            entity.Property(question => question.QuestionText).IsRequired().HasMaxLength(2000);
            entity.Property(question => question.Type).HasConversion<int>();
            entity.HasOne(question => question.Lesson)
                .WithMany()
                .HasForeignKey(question => question.LessonId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(question => question.Creator)
                .WithMany()
                .HasForeignKey(question => question.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LessonQuestionOption>(entity =>
        {
            entity.ToTable("LessonQuestionOptions");
            entity.HasKey(option => option.Id);
            entity.Property(option => option.Text).IsRequired().HasMaxLength(500);
            entity.HasOne(option => option.LessonQuestion)
                .WithMany(question => question.Options)
                .HasForeignKey(option => option.LessonQuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LessonQuestionAnswer>(entity =>
        {
            entity.ToTable("LessonQuestionAnswers");
            entity.HasKey(answer => answer.Id);
            entity.Property(answer => answer.EssayText).HasMaxLength(10000);
            entity.Property(answer => answer.InstructorFeedback).HasMaxLength(2000);
            entity.HasIndex(answer => new { answer.LessonQuestionId, answer.UserId }).IsUnique();
            entity.HasOne(answer => answer.LessonQuestion)
                .WithMany(question => question.Answers)
                .HasForeignKey(answer => answer.LessonQuestionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(answer => answer.User)
                .WithMany()
                .HasForeignKey(answer => answer.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
