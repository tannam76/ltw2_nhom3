import React, { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  BookOpen,
  CheckCircle2,
  ChevronDown,
  ChevronUp,
  Clock,
  FileText,
  Globe,
  Heart,
  HelpCircle,
  Lock,
  PlayCircle,
  ShoppingCart,
  Star,
  Users,
} from 'lucide-react';
import { api, resolveFileUrl } from '../lib/api';
import { formatDate, formatDuration, formatMinutes, formatVnd, getErrorMessage, translateLevel } from '../lib/format';
import { useAuth } from '../contexts/AuthContext';
import { useToast } from '../contexts/ToastContext';
import type { CourseDetail } from '../types';
import { CourseCard } from '../components/CourseCard';
import { Breadcrumb, ErrorState, StarRating } from '../components/ui/CommonUI';
import { getYouTubeEmbedUrl } from '../lib/video';

export function CourseDetailPage() {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { isAuthenticated } = useAuth();
  const toast = useToast();
  const queryClient = useQueryClient();

  const [openSections, setOpenSections] = useState<Record<number, boolean>>({ 0: true });
  const [showPreviewModal, setShowPreviewModal] = useState(false);
  const [reviewRating, setReviewRating] = useState(5);
  const [reviewComment, setReviewComment] = useState('');

  const { data: course, isLoading, isError, refetch } = useQuery({
    queryKey: ['course-detail', id],
    queryFn: async () => (await api.get<CourseDetail>(`/courses/${id}`)).data,
  });

  const enrollFreeMutation = useMutation({
    mutationFn: async () => api.post('/enrollments/free', { courseId: Number(id) }),
    onSuccess: () => {
      toast.success('Đăng ký khóa học thành công!');
      void queryClient.invalidateQueries({ queryKey: ['course-detail', id] });
      navigate(`/learn/${id}`);
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  const addToCartMutation = useMutation({
    mutationFn: async () => api.post('/cart/items', { courseId: Number(id) }),
    onSuccess: () => {
      toast.success('Đã thêm khóa học vào giỏ hàng.');
      void queryClient.invalidateQueries({ queryKey: ['cart'] });
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  const buyNowMutation = useMutation({
    mutationFn: async () => api.post('/cart/items', { courseId: Number(id) }),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['cart'] });
      navigate('/cart');
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  const toggleWishlistMutation = useMutation({
    mutationFn: async () => (await api.post<{ inWishlist: boolean; message: string }>('/wishlist/toggle', { courseId: Number(id) })).data,
    onSuccess: (res) => {
      toast.info(res.message);
      void queryClient.invalidateQueries({ queryKey: ['course-detail', id] });
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  const submitReviewMutation = useMutation({
    mutationFn: async () =>
      api.post('/reviews', { courseId: Number(id), rating: reviewRating, comment: reviewComment }),
    onSuccess: () => {
      toast.success('Cảm ơn bạn đã gửi đánh giá!');
      setReviewComment('');
      void queryClient.invalidateQueries({ queryKey: ['course-detail', id] });
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  if (isLoading) {
    return (
      <div className="mx-auto max-w-7xl px-4 py-12 sm:px-6 lg:px-8">
        <div className="h-80 animate-pulse rounded-3xl bg-slate-200 dark:bg-slate-800" />
      </div>
    );
  }

  if (isError || !course) {
    return (
      <div className="mx-auto max-w-4xl px-4 py-16">
        <ErrorState title="Không tìm thấy khóa học" message="Khóa học có thể đã bị ẩn hoặc không tồn tại." onRetry={() => void refetch()} />
      </div>
    );
  }

  const effectivePrice = course.discountPrice ?? course.price;
  const isFree = effectivePrice <= 0;

  const requireAuth = (action: () => void) => {
    if (!isAuthenticated) {
      toast.info('Vui lòng đăng nhập để thực hiện thao tác này.');
      navigate('/login', { state: { from: `/courses/${course.id}` } });
      return;
    }
    action();
  };

  const objectives = (course.learningObjectives || '').split(';').map((s) => s.trim()).filter(Boolean);
  const requirements = (course.requirements || '').split(';').map((s) => s.trim()).filter(Boolean);

  return (
    <div>
      {/* Dark Hero Header */}
      <section className="bg-slate-900 text-white">
        <div className="mx-auto grid max-w-7xl grid-cols-1 gap-8 px-4 py-12 sm:px-6 lg:grid-cols-12 lg:px-8">
          <div className="lg:col-span-8">
            <Breadcrumb
              items={[
                { label: 'Trang chủ', to: '/' },
                { label: 'Khóa học', to: '/courses' },
                ...(course.categoryName ? [{ label: course.categoryName, to: `/courses?categoryId=${course.categoryId}` }] : []),
                { label: course.title },
              ]}
            />
            <div className="flex flex-wrap gap-2">
              <span className="rounded-lg bg-blue-600/30 px-2.5 py-1 text-xs font-bold text-blue-200">
                {translateLevel(course.level)}
              </span>
              <span className="inline-flex items-center gap-1 rounded-lg bg-white/10 px-2.5 py-1 text-xs">
                <Globe className="h-3.5 w-3.5" /> {course.language}
              </span>
            </div>
            <h1 className="mt-4 text-2xl font-extrabold sm:text-4xl">{course.title}</h1>
            {course.shortDescription && (
              <p className="mt-3 text-base text-slate-300">{course.shortDescription}</p>
            )}
            <div className="mt-5 flex flex-wrap items-center gap-5 text-sm text-slate-300">
              <StarRating rating={course.averageRating} count={course.reviewCount} />
              <span className="inline-flex items-center gap-1.5">
                <Users className="h-4 w-4 text-blue-400" />
                {course.enrollmentCount} học viên
              </span>
              <span className="inline-flex items-center gap-1.5">
                <BookOpen className="h-4 w-4 text-violet-400" />
                {course.lessonCount} bài học
              </span>
              <span className="inline-flex items-center gap-1.5">
                <Clock className="h-4 w-4 text-emerald-400" />
                {formatMinutes(course.totalDurationMinutes)}
              </span>
            </div>
            <div className="mt-5 flex items-center gap-3">
              <img
                src={resolveFileUrl(course.instructorAvatarUrl) || `https://api.dicebear.com/9.x/avataaars/svg?seed=${course.instructorName}`}
                alt={course.instructorName}
                className="h-9 w-9 rounded-full object-cover"
              />
              <div className="text-sm">
                Giảng viên: <span className="font-bold text-white">{course.instructorName}</span>
                {course.instructorHeadline && (
                  <span className="ml-2 text-xs text-slate-400">• {course.instructorHeadline}</span>
                )}
              </div>
            </div>
          </div>

          {/* Sticky Purchase Card */}
          <div className="lg:col-span-4">
            <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white text-slate-900 shadow-2xl dark:border-slate-800 dark:bg-slate-900 dark:text-white">
              <div className="relative aspect-video bg-slate-800">
                <img
                  src={resolveFileUrl(course.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=800&q=80'}
                  alt={course.title}
                  className="h-full w-full object-cover"
                />
                {course.previewVideoUrl && (
                  <button
                    onClick={() => setShowPreviewModal(true)}
                    className="absolute inset-0 flex flex-col items-center justify-center gap-2 bg-slate-950/45 text-white transition hover:bg-slate-950/60"
                  >
                    <PlayCircle className="h-14 w-14 text-white drop-shadow" />
                    <span className="rounded-full bg-white/20 px-3 py-1 text-xs font-bold backdrop-blur-xs">
                      Xem video giới thiệu
                    </span>
                  </button>
                )}
              </div>

              <div className="p-6">
                <div className="flex items-baseline gap-3">
                  <span className="text-3xl font-extrabold text-blue-800 dark:text-blue-300">
                    {formatVnd(effectivePrice)}
                  </span>
                  {course.discountPrice !== null && course.discountPrice !== undefined && course.discountPrice < course.price && (
                    <span className="text-sm text-slate-400 line-through">{formatVnd(course.price)}</span>
                  )}
                </div>

                <div className="mt-5 space-y-3">
                  {course.isEnrolled ? (
                    <Link
                      to={`/learn/${course.id}`}
                      className="flex w-full items-center justify-center gap-2 rounded-xl bg-emerald-600 px-5 py-3.5 text-sm font-bold text-white shadow-sm hover:bg-emerald-700"
                    >
                      <PlayCircle className="h-5 w-5" />
                      Vào học ngay ({Math.round(course.progressPercent)}%)
                    </Link>
                  ) : isFree ? (
                    <button
                      onClick={() => requireAuth(() => enrollFreeMutation.mutate())}
                      disabled={enrollFreeMutation.isPending}
                      className="flex w-full items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-blue-700 to-violet-600 px-5 py-3.5 text-sm font-bold text-white shadow-md hover:opacity-95 disabled:opacity-60"
                    >
                      {enrollFreeMutation.isPending ? 'Đang đăng ký...' : 'Đăng ký học miễn phí'}
                    </button>
                  ) : (
                    <>
                      <button
                        onClick={() => requireAuth(() => buyNowMutation.mutate())}
                        disabled={buyNowMutation.isPending}
                        className="flex w-full items-center justify-center gap-2 rounded-xl bg-gradient-to-r from-blue-700 to-violet-600 px-5 py-3.5 text-sm font-bold text-white shadow-md hover:opacity-95"
                      >
                        Mua khóa học ngay
                      </button>
                      <button
                        onClick={() => requireAuth(() => addToCartMutation.mutate())}
                        disabled={addToCartMutation.isPending}
                        className="flex w-full items-center justify-center gap-2 rounded-xl border border-blue-700 px-5 py-3 text-sm font-bold text-blue-700 hover:bg-blue-50 dark:border-blue-500 dark:text-blue-400 dark:hover:bg-blue-950/40"
                      >
                        <ShoppingCart className="h-4 w-4" />
                        Thêm vào giỏ hàng
                      </button>
                    </>
                  )}

                  <button
                    onClick={() => requireAuth(() => toggleWishlistMutation.mutate())}
                    className={`flex w-full items-center justify-center gap-2 rounded-xl border px-4 py-2.5 text-sm font-semibold transition ${
                      course.isInWishlist
                        ? 'border-rose-300 bg-rose-50 text-rose-600 dark:border-rose-800 dark:bg-rose-950/40'
                        : 'border-slate-200 text-slate-700 hover:bg-slate-50 dark:border-slate-700 dark:text-slate-300 dark:hover:bg-slate-800'
                    }`}
                  >
                    <Heart className={`h-4 w-4 ${course.isInWishlist ? 'fill-rose-500 text-rose-500' : ''}`} />
                    {course.isInWishlist ? 'Đã lưu vào yêu thích' : 'Thêm vào yêu thích'}
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* Main Detail Body */}
      <div className="mx-auto max-w-7xl space-y-12 px-4 py-12 sm:px-6 lg:px-8">
        <div className="grid grid-cols-1 gap-10 lg:grid-cols-12">
          <div className="space-y-10 lg:col-span-8">
            {/* Learning Objectives */}
            {objectives.length > 0 && (
              <div className="rounded-2xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900">
                <h2 className="text-xl font-extrabold">Bạn sẽ học được gì?</h2>
                <div className="mt-4 grid grid-cols-1 gap-3 sm:grid-cols-2">
                  {objectives.map((obj, idx) => (
                    <div key={idx} className="flex items-start gap-2.5 text-sm text-slate-700 dark:text-slate-300">
                      <CheckCircle2 className="mt-0.5 h-4 w-4 shrink-0 text-emerald-600" />
                      <span>{obj}</span>
                    </div>
                  ))}
                </div>
              </div>
            )}

            {/* Description & Requirements */}
            <div className="rounded-2xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900">
              <h2 className="text-xl font-extrabold">Mô tả khóa học</h2>
              <p className="mt-3 whitespace-pre-line text-sm leading-relaxed text-slate-600 dark:text-slate-300">
                {course.description}
              </p>

              {requirements.length > 0 && (
                <div className="mt-6 border-t border-slate-100 pt-5 dark:border-slate-800">
                  <h3 className="text-base font-bold">Yêu cầu đầu vào</h3>
                  <ul className="mt-2 list-disc space-y-1.5 pl-5 text-sm text-slate-600 dark:text-slate-300">
                    {requirements.map((req, idx) => (
                      <li key={idx}>{req}</li>
                    ))}
                  </ul>
                </div>
              )}
            </div>

            {/* Syllabus */}
            <div className="rounded-2xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900">
              <div className="mb-4 flex items-center justify-between">
                <h2 className="text-xl font-extrabold">Nội dung chương trình học</h2>
                <span className="text-xs font-semibold text-slate-500">
                  {course.sections.length} chương • {course.lessonCount} bài học • {formatMinutes(course.totalDurationMinutes)}
                </span>
              </div>

              <div className="space-y-3">
                {course.sections.map((section, idx) => {
                  const isOpen = !!openSections[idx];
                  return (
                    <div key={section.id || idx} className="overflow-hidden rounded-xl border border-slate-200 dark:border-slate-800">
                      <button
                        onClick={() => setOpenSections((p) => ({ ...p, [idx]: !p[idx] }))}
                        className="flex w-full items-center justify-between bg-slate-50 px-4 py-3.5 text-left font-bold text-slate-900 dark:bg-slate-800/60 dark:text-white"
                      >
                        <div>
                          <div className="text-sm">{section.title}</div>
                          {section.description && <div className="text-xs font-normal text-slate-500">{section.description}</div>}
                        </div>
                        <div className="flex items-center gap-2 text-xs font-normal text-slate-500">
                          <span>{section.lessons.length} bài</span>
                          {isOpen ? <ChevronUp className="h-4 w-4" /> : <ChevronDown className="h-4 w-4" />}
                        </div>
                      </button>
                      {isOpen && (
                        <div className="divide-y divide-slate-100 dark:divide-slate-800">
                          {section.lessons.map((lesson) => (
                            <div key={lesson.id} className="flex items-center justify-between gap-3 px-4 py-3 text-sm">
                              <div className="flex items-center gap-3">
                                {lesson.isFreePreview || course.isEnrolled ? (
                                  <PlayCircle className="h-4 w-4 shrink-0 text-blue-600" />
                                ) : (
                                  <Lock className="h-4 w-4 shrink-0 text-slate-400" />
                                )}
                                <span className="font-medium text-slate-800 dark:text-slate-200">{lesson.title}</span>
                                {lesson.isFreePreview && !course.isEnrolled && (
                                  <span className="rounded bg-blue-50 px-2 py-0.5 text-[11px] font-semibold text-blue-700 dark:bg-blue-950 dark:text-blue-300">
                                    Học thử
                                  </span>
                                )}
                              </div>
                              <div className="flex items-center gap-3 text-xs text-slate-500">
                                {lesson.hasQuiz && (
                                  <span className="inline-flex items-center gap-1 text-violet-600">
                                    <HelpCircle className="h-3.5 w-3.5" /> Quiz
                                  </span>
                                )}
                                {lesson.resourceCount > 0 && (
                                  <span className="inline-flex items-center gap-1">
                                    <FileText className="h-3.5 w-3.5" /> {lesson.resourceCount}
                                  </span>
                                )}
                                <span>{formatDuration(lesson.durationSeconds)}</span>
                              </div>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            </div>

            {/* Instructor Bio */}
            <div className="rounded-2xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900">
              <h2 className="text-xl font-extrabold">Thông tin giảng viên</h2>
              <div className="mt-4 flex items-start gap-4">
                <img
                  src={resolveFileUrl(course.instructorAvatarUrl) || `https://api.dicebear.com/9.x/avataaars/svg?seed=${course.instructorName}`}
                  alt={course.instructorName}
                  className="h-16 w-16 rounded-full object-cover"
                />
                <div>
                  <h3 className="text-lg font-bold">{course.instructorName}</h3>
                  {course.instructorHeadline && (
                    <p className="text-sm font-medium text-blue-700 dark:text-blue-400">{course.instructorHeadline}</p>
                  )}
                  <div className="mt-2 flex gap-4 text-xs text-slate-500">
                    <span>{course.instructorTotalCourses} khóa học</span>
                    <span>{course.instructorTotalStudents} học viên</span>
                  </div>
                  {course.instructorBio && (
                    <p className="mt-3 text-sm leading-relaxed text-slate-600 dark:text-slate-300">{course.instructorBio}</p>
                  )}
                </div>
              </div>
            </div>

            {/* Reviews */}
            <div className="rounded-2xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900">
              <h2 className="text-xl font-extrabold">Đánh giá từ học viên ({course.reviewCount})</h2>

              {course.isEnrolled && (
                <form
                  onSubmit={(e: React.FormEvent) => {
                    e.preventDefault();
                    submitReviewMutation.mutate();
                  }}
                  className="mt-4 rounded-xl bg-slate-50 p-4 dark:bg-slate-950"
                >
                  <div className="flex items-center gap-2">
                    <span className="text-sm font-semibold">Đánh giá của bạn:</span>
                    {[1, 2, 3, 4, 5].map((star) => (
                      <button key={star} type="button" onClick={() => setReviewRating(star)}>
                        <Star className={`h-5 w-5 ${star <= reviewRating ? 'fill-amber-400 text-amber-400' : 'text-slate-300'}`} />
                      </button>
                    ))}
                  </div>
                  <textarea
                    value={reviewComment}
                    onChange={(e) => setReviewComment(e.target.value)}
                    rows={3}
                    placeholder="Chia sẻ trải nghiệm học tập của bạn..."
                    className="mt-3 w-full rounded-xl border border-slate-200 bg-white p-3 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-900"
                  />
                  <button
                    type="submit"
                    disabled={submitReviewMutation.isPending}
                    className="mt-2 rounded-xl bg-blue-700 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-800"
                  >
                    {submitReviewMutation.isPending ? 'Đang gửi...' : 'Gửi đánh giá'}
                  </button>
                </form>
              )}

              <div className="mt-6 space-y-4">
                {course.recentReviews.length === 0 ? (
                  <p className="text-sm text-slate-500">Chưa có đánh giá nào cho khóa học này.</p>
                ) : (
                  course.recentReviews.map((rev) => (
                    <div key={rev.id} className="border-b border-slate-100 pb-4 last:border-0 dark:border-slate-800">
                      <div className="flex items-center justify-between">
                        <div className="flex items-center gap-2.5">
                          <img
                            src={rev.userAvatarUrl || `https://api.dicebear.com/9.x/avataaars/svg?seed=${rev.userName}`}
                            alt={rev.userName}
                            className="h-8 w-8 rounded-full object-cover"
                          />
                          <div>
                            <div className="text-sm font-bold">{rev.userName}</div>
                            <div className="text-xs text-slate-400">{formatDate(rev.createdAt)}</div>
                          </div>
                        </div>
                        <div className="flex items-center gap-0.5 text-amber-400">
                          {Array.from({ length: rev.rating }).map((_, i) => (
                            <Star key={i} className="h-3.5 w-3.5 fill-amber-400" />
                          ))}
                        </div>
                      </div>
                      {rev.comment && <p className="mt-2 text-sm text-slate-600 dark:text-slate-300">{rev.comment}</p>}
                    </div>
                  ))
                )}
              </div>
            </div>
          </div>
        </div>

        {/* Related Courses */}
        {course.relatedCourses.length > 0 && (
          <section>
            <h2 className="mb-6 text-2xl font-extrabold">Khóa học liên quan</h2>
            <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
              {course.relatedCourses.map((rc) => (
                <CourseCard key={rc.id} course={rc} />
              ))}
            </div>
          </section>
        )}
      </div>

      {/* Preview Video Modal */}
      {showPreviewModal && course.previewVideoUrl && (
        <div
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/80 p-4 backdrop-blur-xs"
          onClick={() => setShowPreviewModal(false)}
        >
          <div className="w-full max-w-3xl overflow-hidden rounded-2xl bg-black shadow-2xl" onClick={(e) => e.stopPropagation()}>
            <div className="flex items-center justify-between bg-slate-900 px-4 py-3 text-white">
              <span className="text-sm font-bold">Giới thiệu: {course.title}</span>
              <button onClick={() => setShowPreviewModal(false)} className="text-xs font-semibold text-slate-300 hover:text-white">
                Đóng ✕
              </button>
            </div>
            {getYouTubeEmbedUrl(course.previewVideoUrl, true) ? (
              <iframe
                src={getYouTubeEmbedUrl(course.previewVideoUrl, true) ?? undefined}
                title={`Giới thiệu: ${course.title}`}
                className="aspect-video w-full"
                allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
                referrerPolicy="strict-origin-when-cross-origin"
                allowFullScreen
              />
            ) : (
              <video src={resolveFileUrl(course.previewVideoUrl)} controls autoPlay className="aspect-video w-full" />
            )}
          </div>
        </div>
      )}
    </div>
  );
}
