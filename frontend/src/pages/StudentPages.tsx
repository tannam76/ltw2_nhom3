import React, { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Award, Bell, BookOpen, Trash2 } from 'lucide-react';
import { Link } from 'react-router-dom';
import { api, resolveFileUrl } from '../lib/api';
import { formatDate, formatNumber, formatVnd, getErrorMessage } from '../lib/format';
import { useAuth } from '../contexts/AuthContext';
import { useToast } from '../contexts/ToastContext';
import type { Certificate, Course, NotificationItem } from '../types';

interface Enrollment {
  id: number;
  courseId: number;
  enrolledAt: string;
  completedAt?: string;
  progressPercent: number;
  certificateCode?: string;
  course: {
    id: number;
    title: string;
    slug: string;
    shortDescription?: string;
    thumbnailUrl?: string;
    level: string;
    categoryName?: string;
    instructorName: string;
    lessonCount: number;
    totalDurationMinutes: number;
  };
}

export function StudentDashboardPage() {
  const summaryQuery = useQuery({
    queryKey: ['student-summary'],
    queryFn: async () => (await api.get<{
      enrolledCoursesCount: number;
      completedCoursesCount: number;
      completedLessonsCount: number;
      totalWatchedMinutes: number;
      averageProgressPercent: number;
      quizAttemptsCount: number;
      quizPassRate: number;
      certificatesCount: number;
    }>('/progress/summary')).data,
  });
  const enrollmentsQuery = useQuery({
    queryKey: ['my-enrollments'],
    queryFn: async () => (await api.get<Enrollment[]>('/enrollments/my')).data,
  });
  const data = summaryQuery.data;
  const enrollments = enrollmentsQuery.data ?? [];

  if (summaryQuery.isLoading) return <div className="h-40 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  if (!data) return <div className="rounded-2xl border p-6">Không thể tải dữ liệu học tập.</div>;

  const stats = [
    ['Khóa học', data.enrolledCoursesCount, 'bg-blue-50 text-blue-700'],
    ['Đã hoàn thành', data.completedCoursesCount, 'bg-emerald-50 text-emerald-700'],
    ['Bài học', data.completedLessonsCount, 'bg-violet-50 text-violet-700'],
    ['Chứng chỉ', data.certificatesCount, 'bg-amber-50 text-amber-700'],
  ] as const;

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-2xl font-extrabold">Tổng quan học tập</h2>
        <p className="mt-1 text-sm text-slate-500">Tiến độ và kết quả của bạn</p>
      </div>
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {stats.map(([label, value, tone]) => (
          <div key={label} className="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900">
            <div className={`flex h-10 w-10 items-center justify-center rounded-xl ${tone}`}><BookOpen className="h-5 w-5" /></div>
            <div className="mt-4 text-2xl font-extrabold">{formatNumber(value)}</div>
            <div className="mt-1 text-xs font-semibold text-slate-500">{label}</div>
          </div>
        ))}
      </div>
      <div className="grid gap-6 xl:grid-cols-3">
        <div className="rounded-2xl border border-slate-200 bg-white p-5 xl:col-span-2 dark:border-slate-800 dark:bg-slate-900">
          <h3 className="font-bold">Tiếp tục học</h3>
          <div className="mt-4 space-y-3">
            {enrollments.slice(0, 4).map((item) => (
              <Link key={item.id} to={`/learn/${item.courseId}`} className="flex items-center gap-4 rounded-xl border border-slate-100 p-3 hover:border-blue-300 dark:border-slate-800">
                <img src={resolveFileUrl(item.course.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=300&q=70'} alt="" className="h-16 w-24 rounded-lg object-cover" />
                <div className="min-w-0 flex-1">
                  <div className="truncate text-sm font-bold">{item.course.title}</div>
                  <div className="mt-2 h-2 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800"><div className="h-full rounded-full bg-blue-600" style={{ width: `${item.progressPercent}%` }} /></div>
                  <div className="mt-1 text-xs text-slate-500">{Math.round(item.progressPercent)}% hoàn thành</div>
                </div>
              </Link>
            ))}
            {enrollments.length === 0 && <p className="text-sm text-slate-500">Bạn chưa đăng ký khóa học nào.</p>}
          </div>
        </div>
        <div className="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900">
          <h3 className="font-bold">Hiệu suất</h3>
          <dl className="mt-4 space-y-3 text-sm">
            <div className="flex justify-between"><dt className="text-slate-500">Tiến độ trung bình</dt><dd className="font-bold">{data.averageProgressPercent}%</dd></div>
            <div className="flex justify-between"><dt className="text-slate-500">Thời gian học</dt><dd className="font-bold">{data.totalWatchedMinutes} phút</dd></div>
            <div className="flex justify-between"><dt className="text-slate-500">Tỷ lệ quiz đạt</dt><dd className="font-bold">{data.quizPassRate}%</dd></div>
          </dl>
        </div>
      </div>
    </div>
  );
}

export function StudentCoursesPage() {
  const { data = [], isLoading } = useQuery({
    queryKey: ['my-enrollments'],
    queryFn: async () => (await api.get<Enrollment[]>('/enrollments/my')).data,
  });
  if (isLoading) return <div className="h-40 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  return (
    <div className="space-y-5">
      <h2 className="text-2xl font-extrabold">Khóa học của tôi</h2>
      {data.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 p-8 text-center dark:border-slate-800"><BookOpen className="mx-auto h-8 w-8 text-slate-400" /><p className="mt-3 text-sm text-slate-500">Chưa có khóa học nào.</p><Link to="/courses" className="mt-4 inline-block rounded-xl bg-blue-700 px-4 py-2 text-sm font-bold text-white">Khám phá khóa học</Link></div>
      ) : (
        <div className="grid gap-5 md:grid-cols-2 xl:grid-cols-3">
          {data.map((item) => (
            <article key={item.id} className="overflow-hidden rounded-2xl border border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900">
              <img src={resolveFileUrl(item.course.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=700&q=75'} alt="" className="h-40 w-full object-cover" />
              <div className="p-5">
                <div className="text-xs font-semibold text-blue-700">{item.course.categoryName || 'Khóa học'}</div>
                <h3 className="mt-1 line-clamp-2 font-bold">{item.course.title}</h3>
                <div className="mt-3 h-2 overflow-hidden rounded-full bg-slate-100 dark:bg-slate-800"><div className="h-full rounded-full bg-emerald-500" style={{ width: `${item.progressPercent}%` }} /></div>
                <div className="mt-2 flex justify-between text-xs text-slate-500"><span>{Math.round(item.progressPercent)}%</span><span>{item.course.lessonCount} bài học</span></div>
                <Link to={`/learn/${item.courseId}`} className="mt-4 flex w-full justify-center rounded-xl bg-slate-900 px-4 py-2.5 text-sm font-bold text-white dark:bg-blue-700">Vào học</Link>
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}

export function WishlistPage() {
  const toast = useToast();
  const queryClient = useQueryClient();
  const { data = [], isLoading } = useQuery({
    queryKey: ['wishlist'],
    queryFn: async () => (await api.get<Array<{ id: number; courseId: number; course: Course }>>('/wishlist')).data,
  });
  const remove = useMutation({
    mutationFn: async (courseId: number) => api.delete(`/wishlist/${courseId}`),
    onSuccess: () => { toast.success('Đã xóa khỏi danh sách yêu thích.'); void queryClient.invalidateQueries({ queryKey: ['wishlist'] }); },
    onError: (err) => toast.error(getErrorMessage(err)),
  });
  if (isLoading) return <div className="h-40 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  return (
    <div className="space-y-5">
      <h2 className="text-2xl font-extrabold">Danh sách yêu thích</h2>
      {data.length === 0 ? <div className="rounded-2xl border p-10 text-center text-sm text-slate-500">Chưa có khóa học yêu thích.</div> : (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {data.map((item) => (
            <article key={item.id} className="rounded-2xl border border-slate-200 bg-white p-3 dark:border-slate-800 dark:bg-slate-900">
              <Link to={`/courses/${item.courseId}`}><img src={resolveFileUrl(item.course.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=700&q=75'} alt="" className="h-36 w-full rounded-xl object-cover" /><h3 className="mt-3 line-clamp-2 px-1 font-bold">{item.course.title}</h3></Link>
              <div className="mt-3 flex items-center justify-between px-1">
                <span className="text-sm font-bold text-blue-700">{formatVnd(item.course.effectivePrice)}</span>
                <button onClick={() => remove.mutate(item.courseId)} className="rounded-lg p-2 text-rose-500 hover:bg-rose-50"><Trash2 className="h-4 w-4" /></button>
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}

export function CertificatesPage() {
  const toast = useToast();
  const { data = [], isLoading } = useQuery({
    queryKey: ['certificates'],
    queryFn: async () => (await api.get<Certificate[]>('/certificates/my')).data,
  });
  const download = async (code: string) => {
    try {
      const res = await api.get(`/certificates/${code}/download`, { responseType: 'blob' });
      const url = URL.createObjectURL(res.data);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = `ChungChi-${code}.pdf`;
      anchor.click();
      URL.revokeObjectURL(url);
    } catch (err) {
      toast.error(getErrorMessage(err));
    }
  };
  if (isLoading) return <div className="h-40 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  return (
    <div className="space-y-5">
      <h2 className="text-2xl font-extrabold">Chứng chỉ của tôi</h2>
      {data.length === 0 ? <div className="rounded-2xl border p-10 text-center text-sm text-slate-500">Hoàn thành khóa học để nhận chứng chỉ.</div> : (
        <div className="grid gap-4 md:grid-cols-2">
          {data.map((cert) => (
            <article key={cert.id} className={`rounded-2xl border p-5 ${cert.isRevoked ? 'border-rose-200 bg-rose-50/40' : 'border-amber-200 bg-white dark:border-slate-800 dark:bg-slate-900'}`}>
              <div className="flex items-start gap-3"><Award className="h-8 w-8 text-amber-500" /><div><h3 className="font-bold">{cert.courseTitle}</h3><p className="mt-1 text-xs text-slate-500">Mã: {cert.certificateCode}</p><p className="mt-1 text-xs text-slate-500">Cấp ngày {formatDate(cert.issuedAt)}</p></div></div>
              {!cert.isRevoked && <button onClick={() => void download(cert.certificateCode)} className="mt-4 rounded-xl border border-amber-300 px-3 py-2 text-sm font-semibold text-amber-700">Tải PDF</button>}
            </article>
          ))}
        </div>
      )}
    </div>
  );
}

export function NotificationsPage() {
  const toast = useToast();
  const queryClient = useQueryClient();
  const { data, isLoading } = useQuery({
    queryKey: ['notifications'],
    queryFn: async () => (await api.get<{ unreadCount: number; items: NotificationItem[] }>('/notifications')).data,
  });
  const markAll = useMutation({
    mutationFn: async () => api.patch('/notifications/read-all'),
    onSuccess: () => { toast.success('Đã đánh dấu tất cả là đã đọc.'); void queryClient.invalidateQueries({ queryKey: ['notifications'] }); },
  });
  if (isLoading) return <div className="h-40 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  return (
    <div className="space-y-5">
      <div className="flex items-center justify-between"><h2 className="text-2xl font-extrabold">Thông báo</h2><button onClick={() => markAll.mutate()} className="text-sm font-semibold text-blue-700">Đánh dấu tất cả đã đọc</button></div>
      <div className="space-y-3">
        {(data?.items ?? []).map((item) => (
          <button key={item.id} onClick={async () => { if (!item.isRead) await api.patch(`/notifications/${item.id}/read`); void queryClient.invalidateQueries({ queryKey: ['notifications'] }); }} className={`flex w-full gap-3 rounded-2xl border p-4 text-left ${item.isRead ? 'border-slate-200 dark:border-slate-800' : 'border-blue-200 bg-blue-50/40 dark:border-blue-900 dark:bg-blue-950/20'}`}>
            <Bell className="mt-0.5 h-5 w-5 shrink-0 text-blue-600" /><div><div className="text-sm font-bold">{item.title}</div><p className="mt-1 text-sm text-slate-600 dark:text-slate-300">{item.message}</p><div className="mt-2 text-xs text-slate-400">{formatDate(item.createdAt)}</div></div>
          </button>
        ))}
        {(data?.items ?? []).length === 0 && <div className="rounded-2xl border p-10 text-center text-sm text-slate-500">Chưa có thông báo.</div>}
      </div>
    </div>
  );
}

export function ProfilePage() {
  const { user, refreshProfile, setUserDirect } = useAuth();
  const toast = useToast();
  const [fullName, setFullName] = useState(user?.fullName ?? '');
  const [headline, setHeadline] = useState(user?.headline ?? '');
  const [bio, setBio] = useState(user?.bio ?? '');
  const [phoneNumber, setPhoneNumber] = useState(user?.phoneNumber ?? '');
  const mutation = useMutation({
    mutationFn: async () => (await api.put('/auth/profile', { fullName, headline, bio, phoneNumber })).data,
    onSuccess: (data) => { setUserDirect(data); toast.success('Đã cập nhật hồ sơ.'); void refreshProfile(); },
    onError: (err) => toast.error(getErrorMessage(err)),
  });
  const avatarMutation = useMutation({
    mutationFn: async (file: File) => {
      const form = new FormData();
      form.append('file', file);
      return (await api.post('/auth/avatar', form, { headers: { 'Content-Type': 'multipart/form-data' } })).data;
    },
    onSuccess: (data) => { setUserDirect(data); toast.success('Đã cập nhật ảnh đại diện.'); },
  });
  if (!user) return null;
  return (
    <main className="mx-auto min-h-screen max-w-3xl px-4 py-10">
      <Link to="/" className="text-sm font-semibold text-blue-700">← Về trang chủ</Link>
      <h1 className="mt-4 text-2xl font-extrabold">Hồ sơ cá nhân</h1>
      <div className="mt-6 rounded-2xl border border-slate-200 bg-white p-6 dark:border-slate-800 dark:bg-slate-900">
        <div className="flex items-center gap-4">
          <img src={resolveFileUrl(user.avatarUrl) || `https://api.dicebear.com/9.x/avataaars/svg?seed=${user.email}`} alt="" className="h-20 w-20 rounded-full object-cover" />
          <label className="cursor-pointer rounded-xl border px-3 py-2 text-sm font-semibold">Đổi ảnh đại diện<input type="file" accept="image/*" className="hidden" onChange={(e) => e.target.files?.[0] && avatarMutation.mutate(e.target.files[0])} /></label>
        </div>
        <form className="mt-6 grid gap-4" onSubmit={(e: React.FormEvent) => { e.preventDefault(); mutation.mutate(); }}>
          <label className="text-sm font-semibold">Họ tên<input value={fullName} onChange={(e) => setFullName(e.target.value)} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
          <label className="text-sm font-semibold">Chức danh / nghề nghiệp<input value={headline} onChange={(e) => setHeadline(e.target.value)} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
          <label className="text-sm font-semibold">Số điện thoại<input value={phoneNumber} onChange={(e) => setPhoneNumber(e.target.value)} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
          <label className="text-sm font-semibold">Giới thiệu<textarea rows={4} value={bio} onChange={(e) => setBio(e.target.value)} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
          <button disabled={mutation.isPending} className="justify-self-start rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">{mutation.isPending ? 'Đang lưu...' : 'Lưu hồ sơ'}</button>
        </form>
      </div>
    </main>
  );
}
