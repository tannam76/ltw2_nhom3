using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(
        AppDbContext db,
        IConfiguration configuration,
        bool isDevelopment,
        CancellationToken cancellationToken = default)
    {
        // 1. Always ensure 3 core roles exist
        var roleDefinitions = new[]
        {
            ("Admin", "Quản trị viên toàn hệ thống"),
            ("Instructor", "Giảng viên biên soạn và quản lý khóa học"),
            ("Student", "Học viên đăng ký và học tập trực tuyến")
        };

        foreach (var (name, desc) in roleDefinitions)
        {
            if (!await db.Roles.AnyAsync(r => r.Name == name, cancellationToken))
            {
                db.Roles.Add(new Role { Name = name, Description = desc, CreatedAt = DateTime.UtcNow });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        var rolesMap = await db.Roles.ToDictionaryAsync(r => r.Name, r => r, cancellationToken);

        // 2. Always ensure default SystemSettings exist
        var defaultSettings = new (string Key, string Value, string Group, string Desc)[]
        {
            ("PlatformName", "EduPro Academy", "General", "Tên hiển thị của nền tảng học trực tuyến"),
            ("PlatformTagline", "Nền tảng học trực tuyến chuẩn doanh nghiệp", "General", "Khẩu hiệu trang chủ"),
            ("SupportEmail", "support@coursemanagement.vn", "General", "Email hỗ trợ người dùng"),
            ("DefaultCurrency", "VND", "Payment", "Đơn vị tiền tệ mặc định"),
            ("PaymentMode", "Sandbox", "Payment", "Chế độ thanh toán (Sandbox / Production)"),
            ("CertificateMinProgressPercent", "100", "Certificate", "Tỷ lệ hoàn thành bài học tối thiểu để cấp chứng chỉ"),
            ("AllowSelfRegistration", "true", "Security", "Cho phép học viên tự đăng ký tài khoản"),
            ("MaintenanceMode", "false", "General", "Bật/tắt chế độ bảo trì hệ thống")
        };

        foreach (var (key, val, grp, desc) in defaultSettings)
        {
            if (!await db.SystemSettings.AnyAsync(s => s.Key == key, cancellationToken))
            {
                db.SystemSettings.Add(new SystemSetting
                {
                    Key = key,
                    Value = val,
                    Group = grp,
                    Description = desc,
                    UpdatedAt = DateTime.UtcNow,
                    UpdatedBy = "System"
                });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        // 3. Seed Admin from configuration if provided (safe in any environment)
        var adminEmail = configuration["AdminSeed:Email"];
        var adminPassword = configuration["AdminSeed:Password"];
        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            await EnsureUserAsync(db, rolesMap, "Quản trị viên Hệ thống", adminEmail, adminPassword, "Admin",
                "System Administrator", "Quản lý vận hành nền tảng EduPro Academy.", null, cancellationToken);
        }

        // 4. Demo data ONLY in Development & when SeedDemoData != false
        var seedDemo = configuration.GetValue<bool?>("SeedDemoData") ?? isDevelopment;
        if (!isDevelopment || !seedDemo)
        {
            return;
        }

        // Skip rich demo seed if courses already exist
        if (await db.Courses.AnyAsync(cancellationToken))
        {
            return;
        }

        const string demoPassword = "Password123!";

        // Ensure 1 demo Admin if AdminSeed wasn't set
        var admin = await EnsureUserAsync(
            db, rolesMap,
            "Nguyễn Quản Trị",
            adminEmail ?? "admin@coursemanagement.vn",
            adminPassword ?? "Admin@123456",
            "Admin",
            "Quản trị viên cấp cao",
            "Điều hành hệ thống đào tạo trực tuyến CourseManagement LMS.",
            "https://api.dicebear.com/9.x/avataaars/svg?seed=AdminEdu",
            cancellationToken);

        // 5 Instructors
        var instructorSpecs = new[]
        {
            ("TS. Trần Minh Tuấn", "tuan.tran@coursemanagement.vn", "Principal .NET & Cloud Architect", "12 năm kinh nghiệm xây dựng hệ thống phân tán với .NET, Microservices và Azure."),
            ("ThS. Lê Hoàng Nam", "nam.le@coursemanagement.vn", "Senior Frontend & React Lead", "Chuyên gia React, TypeScript, Next.js và kiến trúc Design System hiệu năng cao."),
            ("Nguyễn Thị Lan Anh", "lananh.nguyen@coursemanagement.vn", "AI Engineer & Data Scientist", "Giảng viên Machine Learning, Python và ứng dụng LLM trong doanh nghiệp."),
            ("Phạm Đức Thịnh", "thinh.pham@coursemanagement.vn", "Lead Product & UI/UX Designer", "Hơn 9 năm thiết kế sản phẩm số, Figma Design Systems và nghiên cứu trải nghiệm người dùng."),
            ("Vũ Quốc Bảo", "bao.vu@coursemanagement.vn", "DevOps & Cybersecurity Specialist", "Chuyên gia Docker, Kubernetes, CI/CD và bảo mật ứng dụng Web OWASP.")
        };

        var instructors = new List<User>();
        for (int i = 0; i < instructorSpecs.Length; i++)
        {
            var (name, email, headline, bio) = instructorSpecs[i];
            var u = await EnsureUserAsync(db, rolesMap, name, email, demoPassword, "Instructor", headline, bio,
                $"https://api.dicebear.com/9.x/avataaars/svg?seed=Instructor{i + 1}", cancellationToken);
            instructors.Add(u);
        }

        // 20 Students
        var studentNames = new[]
        {
            "Nguyễn Văn An", "Trần Thị Bích", "Lê Quang Cường", "Phạm Minh Dũng", "Hoàng Thị Hoa",
            "Vũ Đình Khang", "Đặng Thu Linh", "Bùi Quốc Minh", "Đỗ Ngọc Nga", "Hồ Thanh Phong",
            "Ngô Thị Quỳnh", "Dương Văn Sơn", "Lý Thảo Trang", "Trịnh Hữu Uy", "Phan Thị Vân",
            "Võ Xuân Thắng", "Mai Anh Tuấn", "Tạ Ngọc Yến", "Chu Hải Đăng", "Kiều Bảo Châu"
        };

        var students = new List<User>();
        for (int i = 0; i < studentNames.Length; i++)
        {
            var email = $"student{i + 1}@coursemanagement.vn";
            var u = await EnsureUserAsync(db, rolesMap, studentNames[i], email, demoPassword, "Student",
                "Học viên công nghệ", $"Học viên tích cực trên nền tảng EduPro Academy (#{i + 1}).",
                $"https://api.dicebear.com/9.x/avataaars/svg?seed=Student{i + 1}", cancellationToken);
            students.Add(u);
        }

        // 8 Categories
        var categorySpecs = new[]
        {
            ("Lập trình Web", "lap-trinh-web", "Xây dựng ứng dụng Web hiện đại với React, ASP.NET Core, Node.js", "Globe"),
            ("Trí tuệ nhân tạo & Data", "tri-tue-nhan-tao-data", "Python, Machine Learning, Deep Learning và phân tích dữ liệu", "Brain"),
            ("Thiết kế UI/UX", "thiet-ke-ui-ux", "Figma, Design System, Wireframe và trải nghiệm người dùng", "Palette"),
            ("Lập trình Di động", "lap-trinh-di-dong", "React Native, Flutter, iOS và Android chuyên nghiệp", "Smartphone"),
            ("DevOps & Cloud", "devops-cloud", "Docker, Kubernetes, CI/CD, AWS và Azure", "Cloud"),
            ("Cơ sở dữ liệu", "co-so-du-lieu", "SQL Server, PostgreSQL, tối ưu truy vấn và thiết kế CSDL", "Database"),
            ("An toàn thông tin", "an-toan-thong-tin", "Bảo mật ứng dụng Web, OWASP Top 10, Pentest cơ bản", "Shield"),
            ("Kỹ năng mềm & Quản lý", "ky-nang-mem-quan-ly", "Agile/Scrum, Product Management, giao tiếp kỹ thuật", "Briefcase")
        };

        var categories = new List<Category>();
        for (int i = 0; i < categorySpecs.Length; i++)
        {
            var (name, slug, desc, icon) = categorySpecs[i];
            var cat = new Category
            {
                Name = name,
                Slug = slug,
                Description = desc,
                Icon = icon,
                DisplayOrder = i + 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-60)
            };
            categories.Add(cat);
        }
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync(cancellationToken);

        // 20 Courses (17 Published, 2 PendingReview, 1 Draft so all workflows have rich test data)
        var courseSpecs = new (string Title, int CatIdx, int InstIdx, decimal Price, decimal? Discount, CourseLevel Level, CourseStatus Status, bool Featured, string Thumb)[]
        {
            ("ASP.NET Core 10 Web API & Clean Architecture Thực Chiến", 0, 0, 1290000m, 790000m, CourseLevel.Intermediate, CourseStatus.Published, true, "https://images.unsplash.com/photo-1555066931-4365d14bab8c?auto=format&fit=crop&w=900&q=80"),
            ("React 19, TypeScript & Tailwind CSS Từ Zero Đến Chuyên Nghiệp", 0, 1, 1190000m, 690000m, CourseLevel.Beginner, CourseStatus.Published, true, "https://images.unsplash.com/photo-1633356122544-f134324a6cee?auto=format&fit=crop&w=900&q=80"),
            ("Nhập Môn Lập Trình Web Với HTML5, CSS3 & JavaScript ES6+", 0, 1, 0m, null, CourseLevel.Beginner, CourseStatus.Published, false, "https://images.unsplash.com/photo-1498050108023-c5249f4df085?auto=format&fit=crop&w=900&q=80"),
            ("Python Cho Khoa Học Dữ Liệu & Machine Learning Toàn Tập", 1, 2, 1490000m, 890000m, CourseLevel.Beginner, CourseStatus.Published, true, "https://images.unsplash.com/photo-1526374965328-7f61d4dc18c5?auto=format&fit=crop&w=900&q=80"),
            ("Xây Dựng Ứng Dụng AI Với LLM, RAG & Vector Database", 1, 2, 1890000m, 1190000m, CourseLevel.Advanced, CourseStatus.Published, true, "https://images.unsplash.com/photo-1677442136019-21780ecad995?auto=format&fit=crop&w=900&q=80"),
            ("Phân Tích Dữ Liệu Kinh Doanh Với SQL & Power BI", 1, 2, 890000m, 550000m, CourseLevel.Beginner, CourseStatus.Published, false, "https://images.unsplash.com/photo-1551288049-bebda4e38f71?auto=format&fit=crop&w=900&q=80"),
            ("Thiết Kế UI/UX Hiện Đại & Design System Với Figma", 2, 3, 990000m, 590000m, CourseLevel.Beginner, CourseStatus.Published, true, "https://images.unsplash.com/photo-1561070791-2526d30994b5?auto=format&fit=crop&w=900&q=80"),
            ("UX Research & Product Design Cho Nền Tảng Thương Mại Điện Tử", 2, 3, 1090000m, null, CourseLevel.Intermediate, CourseStatus.Published, false, "https://images.unsplash.com/photo-1586717791821-3f44a563fa4c?auto=format&fit=crop&w=900&q=80"),
            ("React Native & Expo: Xây Dựng App Đa Nền Tảng iOS/Android", 3, 1, 1390000m, 850000m, CourseLevel.Intermediate, CourseStatus.Published, true, "https://images.unsplash.com/photo-1512941937669-90a1b58e7e9c?auto=format&fit=crop&w=900&q=80"),
            ("Flutter 3 & Dart: Thiết Kế Ứng Dụng Mobile Hiệu Năng Cao", 3, 1, 0m, null, CourseLevel.Beginner, CourseStatus.Published, false, "https://images.unsplash.com/photo-1551650975-87deedd944c3?auto=format&fit=crop&w=900&q=80"),
            ("Docker, Docker Compose & GitHub Actions CI/CD Thực Chiến", 4, 4, 1150000m, 690000m, CourseLevel.Intermediate, CourseStatus.Published, true, "https://images.unsplash.com/photo-1667372393119-3d4c48d07fc9?auto=format&fit=crop&w=900&q=80"),
            ("Kubernetes & Triển Khai Microservices Trên Cloud", 4, 0, 1790000m, 1290000m, CourseLevel.Advanced, CourseStatus.Published, false, "https://images.unsplash.com/photo-1451187580459-43490279c0fa?auto=format&fit=crop&w=900&q=80"),
            ("Thiết Kế Cơ Sở Dữ Liệu SQL Server & Tối Ưu Hiệu Năng Truy Vấn", 5, 0, 890000m, 490000m, CourseLevel.Intermediate, CourseStatus.Published, false, "https://images.unsplash.com/photo-1544383835-bda2bc66a55d?auto=format&fit=crop&w=900&q=80"),
            ("Entity Framework Core 10 Chuyên Sâu & Xử Lý Concurrency", 5, 0, 950000m, null, CourseLevel.Advanced, CourseStatus.Published, false, "https://images.unsplash.com/photo-1558494949-ef010cbdcc31?auto=format&fit=crop&w=900&q=80"),
            ("Bảo Mật Ứng Dụng Web Theo Chuẩn OWASP Top 10", 6, 4, 1250000m, 750000m, CourseLevel.Intermediate, CourseStatus.Published, true, "https://images.unsplash.com/photo-1550751827-4bd374c3f58b?auto=format&fit=crop&w=900&q=80"),
            ("Kiểm Thử Xâm Nhập Web & API Security Cơ Bản", 6, 4, 0m, null, CourseLevel.Beginner, CourseStatus.Published, false, "https://images.unsplash.com/photo-1563986768609-322da13575f3?auto=format&fit=crop&w=900&q=80"),
            ("Quản Lý Dự Án Phần Mềm Agile, Scrum & Jira Hiệu Quả", 7, 3, 690000m, 390000m, CourseLevel.AllLevels, CourseStatus.Published, false, "https://images.unsplash.com/photo-1531403009284-440f080d1e12?auto=format&fit=crop&w=900&q=80"),
            ("System Design & Kiến Trúc High-Traffic Cho Kỹ Sư Backend", 0, 0, 1990000m, 1490000m, CourseLevel.Advanced, CourseStatus.PendingReview, false, "https://images.unsplash.com/photo-1518770660439-4636190af475?auto=format&fit=crop&w=900&q=80"),
            ("Micro-interactions & Motion Design Với Framer Motion", 2, 3, 790000m, null, CourseLevel.Intermediate, CourseStatus.PendingReview, false, "https://images.unsplash.com/photo-1559028012-481c04fa702d?auto=format&fit=crop&w=900&q=80"),
            ("Lập Trình Rust Cơ Bản Cho Hệ Thống Hiệu Năng Cao", 4, 4, 1350000m, null, CourseLevel.Beginner, CourseStatus.Draft, false, "https://images.unsplash.com/photo-1515879218367-8466d910aaa4?auto=format&fit=crop&w=900&q=80")
        };

        var demoVideoUrls = new[]
        {
            "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerBlazes.mp4",
            "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerEscapes.mp4",
            "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerFun.mp4",
            "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ForBiggerJoy.mp4"
        };

        var courses = new List<Course>();
        for (int i = 0; i < courseSpecs.Length; i++)
        {
            var spec = courseSpecs[i];
            var createdAt = DateTime.UtcNow.AddDays(-50 + i * 2);
            var course = new Course
            {
                Title = spec.Title,
                Slug = SlugHelper.GenerateSlug(spec.Title),
                ShortDescription = $"Khóa học {spec.Title} với lộ trình bài bản, dự án thực tế và bài kiểm tra đánh giá năng lực.",
                Description = $"Khóa học '{spec.Title}' được thiết kế theo tiêu chuẩn doanh nghiệp, kết hợp giữa nền tảng lý thuyết vững chắc và bài tập thực hành chuyên sâu. Học viên sẽ được hướng dẫn từng bước, làm bài kiểm tra trắc nghiệm cuối chương và nhận chứng chỉ hoàn thành có mã xác minh.",
                ThumbnailUrl = spec.Thumb,
                PreviewVideoUrl = demoVideoUrls[i % demoVideoUrls.Length],
                InstructorId = instructors[spec.InstIdx].Id,
                CategoryId = categories[spec.CatIdx].Id,
                Price = spec.Price,
                DiscountPrice = spec.Discount,
                Level = spec.Level,
                Language = "Tiếng Việt",
                Requirements = "Máy tính kết nối Internet; Có tư duy logic cơ bản; Tinh thần chủ động thực hành.",
                LearningObjectives = "Nắm vững kiến thức cốt lõi; Xây dựng dự án thực tế chuẩn kiến trúc; Vượt qua bài kiểm tra và nhận chứng chỉ.",
                Status = spec.Status,
                IsPublished = spec.Status == CourseStatus.Published,
                IsFeatured = spec.Featured,
                TotalDurationMinutes = 240 + (i % 5) * 45,
                CreatedAt = createdAt,
                PublishedAt = spec.Status == CourseStatus.Published ? createdAt.AddDays(1) : null
            };
            courses.Add(course);
        }

        db.Courses.AddRange(courses);
        await db.SaveChangesAsync(cancellationToken);

        // Sections, Lessons, LessonResources, Quizzes, LessonQuestions for each course
        var allLessonsByCourse = new Dictionary<int, List<Lesson>>();
        var allQuizzesByCourse = new Dictionary<int, Quiz>();

        for (int cIdx = 0; cIdx < courses.Count; cIdx++)
        {
            var course = courses[cIdx];
            var section1 = new CourseSection
            {
                CourseId = course.Id,
                Title = "Chương 1: Tổng quan & Nền tảng cốt lõi",
                Description = "Giới thiệu lộ trình, cài đặt môi trường và nắm vững khái niệm nền tảng.",
                Order = 1,
                CreatedAt = course.CreatedAt
            };
            var section2 = new CourseSection
            {
                CourseId = course.Id,
                Title = "Chương 2: Thực hành chuyên sâu & Dự án thực tế",
                Description = "Áp dụng kiến thức vào bài toán thực tế, tối ưu và kiểm thử.",
                Order = 2,
                CreatedAt = course.CreatedAt
            };
            db.CourseSections.AddRange(section1, section2);
            await db.SaveChangesAsync(cancellationToken);

            var lessons = new List<Lesson>
            {
                new()
                {
                    CourseId = course.Id,
                    SectionId = section1.Id,
                    Title = $"Bài 1: Giới thiệu khóa học & Kiến trúc tổng thể",
                    Content = $"Chào mừng bạn đến với khóa học {course.Title}. Trong bài học đầu tiên, chúng ta tìm hiểu mục tiêu đầu ra, công cụ cần thiết và cấu trúc dự án chuẩn.",
                    VideoUrl = demoVideoUrls[0],
                    DurationSeconds = 420,
                    Order = 1,
                    IsFreePreview = true,
                    IsPublished = true,
                    CreatedAt = course.CreatedAt
                },
                new()
                {
                    CourseId = course.Id,
                    SectionId = section1.Id,
                    Title = $"Bài 2: Thiết lập môi trường và nguyên lý cốt lõi",
                    Content = $"Thiết lập công cụ làm việc, tìm hiểu nguyên tắc thiết kế module, tách biệt trách nhiệm và quản lý cấu hình an toàn.",
                    VideoUrl = demoVideoUrls[1],
                    DurationSeconds = 660,
                    Order = 2,
                    IsFreePreview = false,
                    IsPublished = true,
                    CreatedAt = course.CreatedAt
                },
                new()
                {
                    CourseId = course.Id,
                    SectionId = section2.Id,
                    Title = $"Bài 3: Xây dựng tính năng thực tế & Xử lý lỗi",
                    Content = $"Thực hành triển khai luồng nghiệp vụ hoàn chỉnh, kiểm tra tính hợp lệ dữ liệu đầu vào và xử lý ngoại lệ tập trung.",
                    VideoUrl = demoVideoUrls[2],
                    DurationSeconds = 840,
                    Order = 3,
                    IsFreePreview = false,
                    IsPublished = true,
                    CreatedAt = course.CreatedAt
                },
                new()
                {
                    CourseId = course.Id,
                    SectionId = section2.Id,
                    Title = $"Bài 4: Tối ưu hiệu năng, Bảo mật & Tổng kết",
                    Content = $"Áp dụng các kỹ thuật tối ưu truy vấn, kiểm soát quyền truy cập và tổng kết toàn bộ kiến thức trước bài kiểm tra cuối khóa.",
                    VideoUrl = demoVideoUrls[3],
                    DurationSeconds = 720,
                    Order = 4,
                    IsFreePreview = false,
                    IsPublished = true,
                    CreatedAt = course.CreatedAt
                }
            };
            db.Lessons.AddRange(lessons);
            await db.SaveChangesAsync(cancellationToken);
            allLessonsByCourse[course.Id] = lessons;

            db.LessonResources.AddRange(
                new LessonResource
                {
                    LessonId = lessons[0].Id,
                    Title = "Slide bài giảng Chương 1 (PDF)",
                    FileUrl = "https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf",
                    FileType = "pdf",
                    FileSizeBytes = 245760,
                    CreatedAt = course.CreatedAt
                },
                new LessonResource
                {
                    LessonId = lessons[2].Id,
                    Title = "Checklist thực hành & Tài liệu tham khảo",
                    FileUrl = "https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf",
                    FileType = "pdf",
                    FileSizeBytes = 184320,
                    CreatedAt = course.CreatedAt
                });

            // Quiz for each course (attached to last lesson & course)
            var quiz = new Quiz
            {
                CourseId = course.Id,
                LessonId = lessons[^1].Id,
                Title = $"Kiểm tra cuối khóa: {course.Title}",
                Description = "Hoàn thành bài kiểm tra đạt từ 60% trở lên để đủ điều kiện nhận chứng chỉ.",
                PassingScore = 60,
                TimeLimitMinutes = 15,
                MaxAttempts = 5,
                IsPublished = true,
                CreatedAt = course.CreatedAt,
                Questions =
                [
                    new Question
                    {
                        CourseId = course.Id,
                        LessonId = lessons[0].Id,
                        InstructorId = course.InstructorId,
                        Text = $"Mục tiêu chính khi áp dụng kiến trúc chuẩn trong '{course.Title}' là gì?",
                        Explanation = "Kiến trúc tốt giúp tách biệt trách nhiệm, dễ bảo trì, mở rộng và kiểm thử.",
                        Points = 1,
                        Order = 1,
                        Options =
                        [
                            new QuestionOption { Text = "Tách biệt trách nhiệm, dễ bảo trì và kiểm thử", IsCorrect = true, Order = 0 },
                            new QuestionOption { Text = "Viết toàn bộ logic vào một file duy nhất", IsCorrect = false, Order = 1 },
                            new QuestionOption { Text = "Bỏ qua việc kiểm tra dữ liệu đầu vào", IsCorrect = false, Order = 2 },
                            new QuestionOption { Text = "Tăng độ phụ thuộc giữa các thành phần", IsCorrect = false, Order = 3 }
                        ]
                    },
                    new Question
                    {
                        CourseId = course.Id,
                        LessonId = lessons[1].Id,
                        InstructorId = course.InstructorId,
                        Text = "Khi lưu trữ mật khẩu hoặc khóa bí mật trong hệ thống chuyên nghiệp, nguyên tắc nào là bắt buộc?",
                        Explanation = "Mật khẩu phải hash một chiều (BCrypt/Argon2) và secret phải nạp từ biến môi trường / Secret Manager.",
                        Points = 1,
                        Order = 2,
                        Options =
                        [
                            new QuestionOption { Text = "Hash mật khẩu an toàn và tách biệt secret qua biến môi trường", IsCorrect = true, Order = 0 },
                            new QuestionOption { Text = "Lưu mật khẩu dạng văn bản thuần trong database", IsCorrect = false, Order = 1 },
                            new QuestionOption { Text = "Commit file chứa secret key lên repository công khai", IsCorrect = false, Order = 2 },
                            new QuestionOption { Text = "Chỉ kiểm tra phân quyền ở phía giao diện", IsCorrect = false, Order = 3 }
                        ]
                    },
                    new Question
                    {
                        CourseId = course.Id,
                        LessonId = lessons[2].Id,
                        InstructorId = course.InstructorId,
                        Text = "Biện pháp nào giúp tối ưu truy vấn chỉ đọc trong Entity Framework Core?",
                        Explanation = "Sử dụng AsNoTracking() giảm chi phí Change Tracker cho các truy vấn chỉ đọc.",
                        Points = 1,
                        Order = 3,
                        Options =
                        [
                            new QuestionOption { Text = "Sử dụng AsNoTracking() và phân trang phía server", IsCorrect = true, Order = 0 },
                            new QuestionOption { Text = "Tải toàn bộ bảng về RAM rồi lọc bằng vòng lặp", IsCorrect = false, Order = 1 },
                            new QuestionOption { Text = "Thực hiện N+1 truy vấn trong vòng foreach", IsCorrect = false, Order = 2 },
                            new QuestionOption { Text = "Tắt toàn bộ index trong cơ sở dữ liệu", IsCorrect = false, Order = 3 }
                        ]
                    }
                ]
            };
            db.Quizzes.Add(quiz);
            await db.SaveChangesAsync(cancellationToken);
            allQuizzesByCourse[course.Id] = quiz;
        }

        // Coupons
        var coupons = new[]
        {
            new Coupon
            {
                Code = "WELCOME20",
                Description = "Giảm 20% cho học viên mới (tối đa 300.000đ)",
                DiscountType = DiscountType.Percentage,
                DiscountValue = 20m,
                MaxDiscountAmount = 300000m,
                MinOrderAmount = 300000m,
                UsageLimit = 500,
                UsedCount = 12,
                StartsAt = DateTime.UtcNow.AddDays(-30),
                ExpiresAt = DateTime.UtcNow.AddMonths(6),
                IsActive = true
            },
            new Coupon
            {
                Code = "SINHVIEN50",
                Description = "Ưu đãi sinh viên giảm 50% (tối đa 500.000đ)",
                DiscountType = DiscountType.Percentage,
                DiscountValue = 50m,
                MaxDiscountAmount = 500000m,
                MinOrderAmount = 500000m,
                UsageLimit = 200,
                UsedCount = 5,
                StartsAt = DateTime.UtcNow.AddDays(-15),
                ExpiresAt = DateTime.UtcNow.AddMonths(3),
                IsActive = true
            },
            new Coupon
            {
                Code = "FLASH100K",
                Description = "Giảm trực tiếp 100.000đ cho đơn hàng từ 400.000đ",
                DiscountType = DiscountType.FixedAmount,
                DiscountValue = 100000m,
                MinOrderAmount = 400000m,
                UsageLimit = 100,
                UsedCount = 3,
                StartsAt = DateTime.UtcNow.AddDays(-10),
                ExpiresAt = DateTime.UtcNow.AddMonths(2),
                IsActive = true
            }
        };
        db.Coupons.AddRange(coupons);
        await db.SaveChangesAsync(cancellationToken);

        // Sample Orders, Payments, Enrollments, Progress, Certificates, Reviews
        var publishedCourses = courses.Where(c => c.Status == CourseStatus.Published).ToList();
        var reviewComments = new[]
        {
            "Khóa học rất chi tiết, ví dụ sát thực tế doanh nghiệp. Giảng viên giải thích dễ hiểu!",
            "Lộ trình học rõ ràng từ cơ bản đến nâng cao, phần bài tập thực hành rất hữu ích.",
            "Chất lượng video tốt, tài liệu đính kèm đầy đủ. Đáng đồng tiền bát gạo!",
            "Mình đã áp dụng được ngay kiến thức vào đồ án và công việc thực tế.",
            "Bài kiểm tra cuối khóa giúp ôn tập lại toàn bộ kiến thức trọng tâm."
        };

        var rng = new Random(2026);
        int orderSeq = 1;

        for (int sIdx = 0; sIdx < students.Count; sIdx++)
        {
            var student = students[sIdx];
            // Enroll each student in 2-3 courses
            var coursePicks = new[]
            {
                publishedCourses[sIdx % publishedCourses.Count],
                publishedCourses[(sIdx + 3) % publishedCourses.Count]
            }.Distinct().ToList();

            foreach (var course in coursePicks)
            {
                var effectivePrice = course.DiscountPrice ?? course.Price;
                int? orderId = null;
                var enrolledAt = DateTime.UtcNow.AddDays(-rng.Next(2, 30));

                if (effectivePrice > 0)
                {
                    var orderCode = $"ORD-2026-{orderSeq:D5}";
                    orderSeq++;
                    var order = new Order
                    {
                        OrderCode = orderCode,
                        UserId = student.Id,
                        SubtotalAmount = effectivePrice,
                        DiscountAmount = 0m,
                        TotalAmount = effectivePrice,
                        Status = OrderStatus.Paid,
                        CreatedAt = enrolledAt,
                        PaidAt = enrolledAt.AddMinutes(2),
                        Items =
                        [
                            new OrderItem
                            {
                                CourseId = course.Id,
                                CourseTitle = course.Title,
                                UnitPrice = effectivePrice,
                                DiscountAmount = 0m,
                                FinalPrice = effectivePrice
                            }
                        ]
                    };
                    db.Orders.Add(order);
                    await db.SaveChangesAsync(cancellationToken);
                    orderId = order.Id;

                    db.Payments.Add(new Payment
                    {
                        OrderId = order.Id,
                        UserId = student.Id,
                        TransactionCode = $"TXN-SANDBOX-{orderCode}",
                        Provider = "Sandbox",
                        Amount = effectivePrice,
                        Currency = "VND",
                        Status = PaymentStatus.Succeeded,
                        IdempotencyKey = $"seed-{orderCode}",
                        PaidAt = order.PaidAt,
                        CreatedAt = enrolledAt
                    });
                    await db.SaveChangesAsync(cancellationToken);
                }

                bool isCompletedCourse = sIdx < 6 && course.Id == coursePicks[0].Id;
                var lessons = allLessonsByCourse[course.Id];

                var enrollment = new Enrollment
                {
                    UserId = student.Id,
                    CourseId = course.Id,
                    OrderId = orderId,
                    EnrolledAt = enrolledAt,
                    CompletedAt = isCompletedCourse ? enrolledAt.AddDays(5) : null,
                    ProgressPercent = isCompletedCourse ? 100m : 50m,
                    LastAccessedLessonId = isCompletedCourse ? lessons[^1].Id : lessons[1].Id,
                    LastAccessedAt = enrolledAt.AddDays(1)
                };
                db.Enrollments.Add(enrollment);
                await db.SaveChangesAsync(cancellationToken);

                int completedLessonsCount = isCompletedCourse ? lessons.Count : 2;
                for (int lIdx = 0; lIdx < completedLessonsCount; lIdx++)
                {
                    db.LessonProgresses.Add(new LessonProgress
                    {
                        UserId = student.Id,
                        LessonId = lessons[lIdx].Id,
                        IsCompleted = true,
                        WatchedSeconds = lessons[lIdx].DurationSeconds,
                        LastPositionSeconds = lessons[lIdx].DurationSeconds,
                        CompletedAt = enrolledAt.AddHours(lIdx + 2),
                        UpdatedAt = enrolledAt.AddHours(lIdx + 2)
                    });
                }

                if (isCompletedCourse)
                {
                    var quiz = allQuizzesByCourse[course.Id];
                    db.QuizAttempts.Add(new QuizAttempt
                    {
                        QuizId = quiz.Id,
                        UserId = student.Id,
                        StartedAt = enrolledAt.AddDays(5).AddMinutes(-10),
                        SubmittedAt = enrolledAt.AddDays(5),
                        Score = 100m,
                        CorrectCount = quiz.Questions.Count,
                        TotalQuestions = quiz.Questions.Count,
                        Passed = true,
                        TimeSpentSeconds = 360,
                        IsCompleted = true
                    });

                    var instructor = instructors.First(ins => ins.Id == course.InstructorId);
                    db.Certificates.Add(new Certificate
                    {
                        UserId = student.Id,
                        CourseId = course.Id,
                        EnrollmentId = enrollment.Id,
                        CertificateCode = $"CERT-2026-{course.Id:D3}{student.Id:D4}",
                        StudentName = student.FullName,
                        CourseTitle = course.Title,
                        InstructorName = instructor.FullName,
                        IssuedAt = enrolledAt.AddDays(5)
                    });
                }

                // Add review from first 12 students
                if (sIdx < 12)
                {
                    db.Reviews.Add(new Review
                    {
                        UserId = student.Id,
                        CourseId = course.Id,
                        Rating = (sIdx + course.Id) % 5 == 0 ? 4 : 5,
                        Comment = reviewComments[(sIdx + course.Id) % reviewComments.Length],
                        IsVisible = true,
                        CreatedAt = enrolledAt.AddDays(2)
                    });
                }
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        // Recalculate Course statistics (EnrollmentCount, ReviewCount, AverageRating)
        foreach (var course in courses)
        {
            var enrollCount = await db.Enrollments.CountAsync(e => e.CourseId == course.Id, cancellationToken);
            var reviews = await db.Reviews.Where(r => r.CourseId == course.Id && r.IsVisible).ToListAsync(cancellationToken);
            course.EnrollmentCount = enrollCount;
            course.ReviewCount = reviews.Count;
            course.AverageRating = reviews.Count > 0 ? Math.Round((decimal)reviews.Average(r => r.Rating), 2) : 0m;
        }
        await db.SaveChangesAsync(cancellationToken);

        // Notifications & AuditLogs sample
        db.Notifications.AddRange(
            new Notification
            {
                UserId = students[0].Id,
                Title = "Chứng chỉ khóa học đã sẵn sàng",
                Message = $"Chúc mừng bạn đã hoàn thành khóa học và nhận chứng chỉ từ EduPro Academy.",
                Type = "Certificate",
                LinkUrl = "/student/certificates",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            new Notification
            {
                UserId = admin.Id,
                Title = "Có 2 khóa học mới chờ phê duyệt",
                Message = "Giảng viên vừa gửi yêu cầu xét duyệt 2 khóa học mới. Vui lòng kiểm tra trong mục Quản lý khóa học.",
                Type = "Course",
                LinkUrl = "/admin/courses",
                CreatedAt = DateTime.UtcNow.AddHours(-4)
            });

        db.AuditLogs.Add(new AuditLog
        {
            UserId = admin.Id,
            UserEmail = admin.Email,
            Action = "SeedDatabase",
            EntityName = "System",
            Details = "Khởi tạo dữ liệu mẫu tiếng Việt cho môi trường Development (1 Admin, 5 Giảng viên, 20 Học viên, 8 Danh mục, 20 Khóa học).",
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<User> EnsureUserAsync(
        AppDbContext db,
        Dictionary<string, Role> rolesMap,
        string fullName,
        string email,
        string password,
        string roleName,
        string? headline,
        string? bio,
        string? avatarUrl,
        CancellationToken cancellationToken)
    {
        var existing = await db.Users
            .Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (existing is not null)
        {
            if (rolesMap.TryGetValue(roleName, out var role) && !existing.UserRoles.Any(ur => ur.RoleId == role.Id))
            {
                db.UserRoles.Add(new UserRole { UserId = existing.Id, RoleId = role.Id, AssignedAt = DateTime.UtcNow });
                await db.SaveChangesAsync(cancellationToken);
            }
            return existing;
        }

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = UserService.HashPassword(password),
            Role = roleName,
            Headline = headline,
            Bio = bio,
            AvatarUrl = avatarUrl,
            CreatedAt = DateTime.UtcNow.AddDays(-45)
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        if (rolesMap.TryGetValue(roleName, out var targetRole))
        {
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = targetRole.Id, AssignedAt = DateTime.UtcNow });
            await db.SaveChangesAsync(cancellationToken);
        }

        return user;
    }
}
