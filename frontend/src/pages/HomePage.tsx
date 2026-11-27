import { Link } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import {
  ArrowRight,
  Award,
  BookOpen,
  CheckCircle2,
  FolderOpen,
  PlayCircle,
  Sparkles,
  Star,
  TrendingUp,
  Users,
} from 'lucide-react';
import { api } from '../lib/api';
import { formatNumber } from '../lib/format';
import type { Category, Course } from '../types';
import { CourseCard } from '../components/CourseCard';
import { CardSkeletonGrid, ErrorState } from '../components/ui/CommonUI';

interface HomePayload {
  featuredCourses: Course[];
  newestCourses: Course[];
  topRatedCourses: Course[];
  categories: Category[];
  instructors: Array<{
    id: number;
    fullName: string;
    avatarUrl?: string;
    headline?: string;
    bio?: string;
    courseCount: number;
    totalStudents: number;
    averageRating: number;
  }>;
  testimonials: Array<{
    id: number;
    studentName: string;
    studentAvatar?: string;
    rating: number;
    comment: string;
    courseId: number;
    courseTitle: string;
  }>;
  stats: {
    totalCourses: number;
    totalStudents: number;
    totalInstructors: number;
    totalEnrollments: number;
    totalCertificates: number;
  };
}

export function HomePage() {
  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['home-data'],
    queryFn: async () => (await api.get<HomePayload>('/courses/home')).data,
  });

  return (
    <div>
      {/* Hero Banner */}
      <section className="relative overflow-hidden bg-gradient-to-br from-blue-950 via-blue-900 to-violet-900 text-white">
        <div className="pointer-events-none absolute -top-24 -right-24 h-96 w-96 rounded-full bg-violet-500/20 blur-3xl" />
        <div className="pointer-events-none absolute -bottom-24 -left-24 h-96 w-96 rounded-full bg-blue-400/20 blur-3xl" />

        <div className="mx-auto grid max-w-7xl grid-cols-1 items-center gap-10 px-4 py-16 sm:px-6 lg:grid-cols-12 lg:px-8 lg:py-24">
          <div className="lg:col-span-7">
            <span className="inline-flex items-center gap-2 rounded-full border border-white/20 bg-white/10 px-3.5 py-1.5 text-xs font-semibold text-blue-100 backdrop-blur-xs">
              <Sparkles className="h-3.5 w-3.5 text-amber-300" />
              Nền tảng học trực tuyến thế hệ mới
            </span>
            <h1 className="mt-5 text-3xl leading-tight font-extrabold tracking-tight sm:text-5xl">
              Nâng tầm sự nghiệp công nghệ với lộ trình học thực chiến
            </h1>
            <p className="mt-4 max-w-2xl text-base leading-relaxed text-blue-100 sm:text-lg">
              Học cùng chuyên gia đầu ngành qua video HD, tài liệu chuẩn hóa, bài kiểm tra trắc nghiệm tương tác và nhận chứng chỉ PDF có mã xác minh minh bạch.
            </p>
            <div className="mt-8 flex flex-wrap gap-4">
              <Link
                to="/courses"
                className="inline-flex items-center gap-2 rounded-xl bg-white px-6 py-3.5 text-sm font-bold text-blue-900 shadow-lg transition hover:bg-blue-50"
              >
                Khám phá khóa học
                <ArrowRight className="h-4 w-4" />
              </Link>
              <Link
                to="/verify-certificate"
                className="inline-flex items-center gap-2 rounded-xl border border-white/30 bg-white/10 px-6 py-3.5 text-sm font-bold text-white backdrop-blur-xs transition hover:bg-white/20"
              >
                <Award className="h-4 w-4" />
                Xác minh chứng chỉ
              </Link>
            </div>

            <div className="mt-10 grid grid-cols-3 gap-4 border-t border-white/15 pt-6 sm:max-w-lg">
              <div>
                <div className="text-2xl font-extrabold">{formatNumber(data?.stats.totalCourses ?? 0)}+</div>
                <div className="text-xs text-blue-200">Khóa học chất lượng</div>
              </div>
              <div>
                <div className="text-2xl font-extrabold">{formatNumber(data?.stats.totalEnrollments ?? 0)}+</div>
                <div className="text-xs text-blue-200">Lượt đăng ký học</div>
              </div>
              <div>
                <div className="text-2xl font-extrabold">{formatNumber(data?.stats.totalCertificates ?? 0)}+</div>
                <div className="text-xs text-blue-200">Chứng chỉ đã cấp</div>
              </div>
            </div>
          </div>

          <div className="lg:col-span-5">
            <div className="relative rounded-3xl border border-white/20 bg-white/10 p-3 shadow-2xl backdrop-blur-md">
              <img
                src="https://images.unsplash.com/photo-1522202176988-66273c2fd55f?auto=format&fit=crop&w=900&q=80"
                alt="Học trực tuyến tại EduPro LMS"
                className="aspect-4/3 w-full rounded-2xl object-cover"
              />
              <div className="mt-3 grid grid-cols-2 gap-3 text-xs">
                <div className="flex items-center gap-2 rounded-xl bg-slate-950/60 p-3">
                  <PlayCircle className="h-5 w-5 text-violet-300" />
                  <div>
                    <div className="font-bold">Lưu tiến độ tự động</div>
                    <div className="text-slate-300">Tiếp tục mọi lúc mọi nơi</div>
                  </div>
                </div>
                <div className="flex items-center gap-2 rounded-xl bg-slate-950/60 p-3">
                  <CheckCircle2 className="h-5 w-5 text-emerald-300" />
                  <div>
                    <div className="font-bold">Chứng chỉ xác thực</div>
                    <div className="text-slate-300">Xuất PDF chuẩn quốc tế</div>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      <div className="mx-auto max-w-7xl space-y-16 px-4 py-14 sm:px-6 lg:px-8">
        {isError && <ErrorState message="Không thể kết nối máy chủ để tải dữ liệu trang chủ." onRetry={() => void refetch()} />}

        {/* Categories */}
        <section>
          <div className="mb-6 flex items-end justify-between">
            <div>
              <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white">Danh mục khóa học</h2>
              <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Chọn lĩnh vực bạn muốn chinh phục</p>
            </div>
            <Link to="/courses" className="text-sm font-semibold text-blue-700 hover:underline dark:text-blue-400">
              Xem tất cả →
            </Link>
          </div>

          <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
            {(data?.categories ?? []).map((cat) => (
              <Link
                key={cat.id}
                to={`/courses?categoryId=${cat.id}`}
                className="group rounded-2xl border border-slate-200 bg-white p-5 transition hover:-translate-y-0.5 hover:border-blue-400 hover:shadow-md dark:border-slate-800 dark:bg-slate-900"
              >
                <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-blue-50 text-blue-700 group-hover:bg-blue-700 group-hover:text-white dark:bg-blue-950/70 dark:text-blue-300">
                  <FolderOpen className="h-5 w-5" />
                </div>
                <h3 className="mt-3 font-bold text-slate-900 dark:text-white">{cat.name}</h3>
                <p className="mt-1 text-xs text-slate-500 dark:text-slate-400">{cat.courseCount} khóa học</p>
              </Link>
            ))}
          </div>
        </section>

        {/* Featured Courses */}
        <section>
          <div className="mb-6 flex items-end justify-between">
            <div>
              <h2 className="flex items-center gap-2 text-2xl font-extrabold text-slate-900 dark:text-white">
                <TrendingUp className="h-6 w-6 text-violet-600" />
                Khóa học nổi bật
              </h2>
              <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Được học viên lựa chọn nhiều nhất</p>
            </div>
            <Link to="/courses?sortBy=popular" className="text-sm font-semibold text-blue-700 hover:underline dark:text-blue-400">
              Xem thêm →
            </Link>
          </div>
          {isLoading ? (
            <CardSkeletonGrid count={4} />
          ) : (
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
              {(data?.featuredCourses ?? []).slice(0, 4).map((course) => (
                <CourseCard key={course.id} course={course} />
              ))}
            </div>
          )}
        </section>

        {/* Newest Courses */}
        <section>
          <div className="mb-6 flex items-end justify-between">
            <div>
              <h2 className="flex items-center gap-2 text-2xl font-extrabold text-slate-900 dark:text-white">
                <BookOpen className="h-6 w-6 text-blue-700" />
                Khóa học mới nhất
              </h2>
              <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Nội dung cập nhật công nghệ mới nhất</p>
            </div>
            <Link to="/courses?sortBy=newest" className="text-sm font-semibold text-blue-700 hover:underline dark:text-blue-400">
              Xem thêm →
            </Link>
          </div>
          {isLoading ? (
            <CardSkeletonGrid count={4} />
          ) : (
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
              {(data?.newestCourses ?? []).slice(0, 4).map((course) => (
                <CourseCard key={course.id} course={course} />
              ))}
            </div>
          )}
        </section>

        {/* Top Rated Courses */}
        <section>
          <div className="mb-6 flex items-end justify-between">
            <div>
              <h2 className="flex items-center gap-2 text-2xl font-extrabold text-slate-900 dark:text-white">
                <Star className="h-6 w-6 fill-amber-400 text-amber-400" />
                Khóa học được đánh giá cao
              </h2>
              <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Điểm đánh giá xuất sắc từ học viên đã hoàn thành</p>
            </div>
            <Link to="/courses?sortBy=rating" className="text-sm font-semibold text-blue-700 hover:underline dark:text-blue-400">
              Xem thêm →
            </Link>
          </div>
          {isLoading ? (
            <CardSkeletonGrid count={4} />
          ) : (
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
              {(data?.topRatedCourses ?? []).slice(0, 4).map((course) => (
                <CourseCard key={course.id} course={course} />
              ))}
            </div>
          )}
        </section>

        {/* Instructors */}
        <section className="rounded-3xl bg-gradient-to-br from-blue-50 to-violet-50 p-6 sm:p-10 dark:from-slate-900 dark:to-slate-900">
          <div className="mb-8 text-center">
            <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white">Đội ngũ giảng viên chuyên gia</h2>
            <p className="mt-1 text-sm text-slate-600 dark:text-slate-400">Những kỹ sư, kiến trúc sư và nhà thiết kế giàu kinh nghiệm thực chiến</p>
          </div>
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-5">
            {(data?.instructors ?? []).map((inst) => (
              <div
                key={inst.id}
                className="flex flex-col items-center rounded-2xl border border-slate-200/80 bg-white p-5 text-center shadow-xs dark:border-slate-800 dark:bg-slate-950"
              >
                <img
                  src={inst.avatarUrl || `https://api.dicebear.com/9.x/avataaars/svg?seed=${inst.fullName}`}
                  alt={inst.fullName}
                  className="h-16 w-16 rounded-full border-2 border-blue-100 object-cover"
                />
                <h3 className="mt-3 text-sm font-bold text-slate-900 dark:text-white">{inst.fullName}</h3>
                <p className="mt-1 line-clamp-2 text-xs text-blue-700 dark:text-blue-400">{inst.headline}</p>
                <div className="mt-3 flex items-center gap-3 text-xs text-slate-500">
                  <span className="inline-flex items-center gap-1">
                    <Users className="h-3.5 w-3.5" /> {inst.totalStudents}
                  </span>
                  <span className="inline-flex items-center gap-1">
                    <BookOpen className="h-3.5 w-3.5" /> {inst.courseCount} khóa
                  </span>
                </div>
              </div>
            ))}
          </div>
        </section>

        {/* Testimonials */}
        {(data?.testimonials?.length ?? 0) > 0 && (
          <section>
            <div className="mb-8 text-center">
              <h2 className="text-2xl font-extrabold text-slate-900 dark:text-white">Phản hồi từ học viên</h2>
              <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Hàng ngàn học viên đã nâng cao năng lực cùng EduPro LMS</p>
            </div>
            <div className="grid grid-cols-1 gap-6 md:grid-cols-3">
              {data!.testimonials.slice(0, 3).map((t) => (
                <div
                  key={t.id}
                  className="rounded-2xl border border-slate-200 bg-white p-6 shadow-xs dark:border-slate-800 dark:bg-slate-900"
                >
                  <div className="flex items-center gap-1 text-amber-400">
                    {Array.from({ length: t.rating }).map((_, idx) => (
                      <Star key={idx} className="h-4 w-4 fill-amber-400" />
                    ))}
                  </div>
                  <p className="mt-3 text-sm leading-relaxed text-slate-600 dark:text-slate-300">“{t.comment}”</p>
                  <div className="mt-5 flex items-center gap-3 border-t border-slate-100 pt-4 dark:border-slate-800">
                    <img
                      src={t.studentAvatar || `https://api.dicebear.com/9.x/avataaars/svg?seed=${t.studentName}`}
                      alt={t.studentName}
                      className="h-10 w-10 rounded-full object-cover"
                    />
                    <div className="min-w-0">
                      <div className="truncate text-sm font-bold text-slate-900 dark:text-white">{t.studentName}</div>
                      <Link to={`/courses/${t.courseId}`} className="block truncate text-xs text-blue-700 hover:underline dark:text-blue-400">
                        {t.courseTitle}
                      </Link>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          </section>
        )}
      </div>
    </div>
  );
}
