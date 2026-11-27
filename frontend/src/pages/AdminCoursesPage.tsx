import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Edit3, ListVideo, Plus, Search, Settings2, Star, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { api, resolveFileUrl } from '../lib/api';
import { formatVnd, getErrorMessage, translateCourseStatus, translateLevel } from '../lib/format';
import { useToast } from '../contexts/ToastContext';
import type { Course, PagedResult } from '../types';

interface CourseForm {
  title: string;
  shortDescription: string;
  description: string;
  thumbnailUrl: string;
  previewVideoUrl: string;
  categoryId?: number;
  price: number;
  discountPrice?: number;
  level: number;
  language: string;
  requirements: string;
  learningObjectives: string;
  instructorId?: number;
  isPublished?: boolean;
}

const emptyForm: CourseForm = {
  title: '',
  shortDescription: '',
  description: '',
  thumbnailUrl: '',
  previewVideoUrl: '',
  price: 0,
  level: 1,
  language: 'Tiếng Việt',
  requirements: '',
  learningObjectives: '',
};

export function AdminCoursesPage() {
  const toast = useToast();
  const queryClient = useQueryClient();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [page, setPage] = useState(1);
  const [editing, setEditing] = useState<Course | null>(null);
  const [creating, setCreating] = useState(false);
  const [form, setForm] = useState<CourseForm>(emptyForm);
  const [statusEditing, setStatusEditing] = useState<Course | null>(null);
  const [nextStatus, setNextStatus] = useState('');
  const [statusReason, setStatusReason] = useState('');

  const coursesQuery = useQuery({
    queryKey: ['admin-courses', search, status, page],
    queryFn: async () => (await api.get<{ items: Course[]; totalCount: number; pageNumber: number; pageSize: number }>(
      '/admin/courses',
      { params: { search, status: status || undefined, pageNumber: page, pageSize: 20 } },
    )).data,
  });
  const categoriesQuery = useQuery({
    queryKey: ['categories-admin'],
    queryFn: async () => (await api.get<Array<{ id: number; name: string }>>('/categories', { params: { includeInactive: true } })).data,
  });
  const instructorsQuery = useQuery({
    queryKey: ['instructors-admin'],
    queryFn: async () => (await api.get<PagedResult<{ id: number; fullName: string }>>('/users', { params: { role: 'Instructor', pageSize: 50 } })).data,
  });

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['admin-courses'] });
    void queryClient.invalidateQueries({ queryKey: ['admin-dashboard'] });
  };

  const approve = useMutation({
    mutationFn: (id: number) => api.patch(`/admin/courses/${id}/approve`),
    onSuccess: () => { toast.success('Đã duyệt và xuất bản khóa học.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const reject = useMutation({
    mutationFn: ({ id, reason }: { id: number; reason: string }) => api.patch(`/admin/courses/${id}/reject`, { reason }),
    onSuccess: () => { toast.success('Đã từ chối khóa học.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const featured = useMutation({
    mutationFn: (id: number) => api.patch(`/admin/courses/${id}/featured`),
    onSuccess: () => { toast.success('Đã cập nhật khóa học nổi bật.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const archive = useMutation({
    mutationFn: (id: number) => api.patch(`/courses/${id}/archive`),
    onSuccess: () => { toast.success('Đã lưu trữ khóa học.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const remove = useMutation({
    mutationFn: (id: number) => api.delete(`/courses/${id}`),
    onSuccess: () => { toast.success('Đã xóa khóa học.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const changeStatus = useMutation({
    mutationFn: async () => {
      if (!statusEditing) return;
      await api.patch(`/admin/courses/${statusEditing.id}/status`, {
        status: nextStatus,
        reason: statusReason || undefined,
      });
    },
    onSuccess: () => {
      toast.success('Đã cập nhật trạng thái khóa học.');
      setStatusEditing(null);
      setNextStatus('');
      setStatusReason('');
      refresh();
    },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const save = useMutation({
    mutationFn: async () => {
      if (editing) {
        await api.put(`/courses/${editing.id}`, {
          ...form,
          thumbnailUrl: form.thumbnailUrl || null,
          previewVideoUrl: form.previewVideoUrl || null,
          discountPrice: form.discountPrice || null,
          isPublished: form.isPublished,
        });
      } else {
        await api.post('/courses', {
          ...form,
          thumbnailUrl: form.thumbnailUrl || null,
          previewVideoUrl: form.previewVideoUrl || null,
          discountPrice: form.discountPrice || null,
        });
      }
    },
    onSuccess: () => {
      toast.success(editing ? 'Đã cập nhật khóa học.' : 'Đã tạo khóa học bản nháp.');
      setEditing(null);
      setCreating(false);
      setForm(emptyForm);
      refresh();
    },
    onError: (error) => toast.error(getErrorMessage(error)),
  });

  const openEdit = (course: Course) => {
    const levelValues: Record<string, CourseForm['level']> = {
      AllLevels: 0,
      Beginner: 1,
      Intermediate: 2,
      Advanced: 3,
    };
    setEditing(course);
    setCreating(false);
    setForm({
      title: course.title,
      shortDescription: course.shortDescription ?? '',
      description: course.description,
      thumbnailUrl: course.thumbnailUrl ?? '',
      previewVideoUrl: course.previewVideoUrl ?? '',
      categoryId: course.categoryId,
      price: course.price,
      discountPrice: course.discountPrice,
      level: levelValues[course.level] ?? 1,
      language: course.language,
      requirements: course.requirements ?? '',
      learningObjectives: course.learningObjectives ?? '',
      isPublished: course.isPublished,
    });
  };

  const openCreate = () => {
    setEditing(null);
    setCreating(true);
    setForm(emptyForm);
  };

  const handleReject = (course: Course) => {
    const reason = window.prompt(`Lý do từ chối khóa học "${course.title}"`, course.rejectionReason ?? '');
    if (reason !== null) reject.mutate({ id: course.id, reason });
  };

  const handleDelete = (course: Course) => {
    if (window.confirm(`Xóa khóa học "${course.title}"? Thao tác không thể hoàn tác.`)) remove.mutate(course.id);
  };

  const openStatusEditor = (course: Course) => {
    setStatusEditing(course);
    setNextStatus(course.status);
    setStatusReason(course.rejectionReason ?? '');
  };

  const data = coursesQuery.data;
  const totalPages = data ? Math.max(1, Math.ceil(data.totalCount / data.pageSize)) : 1;

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div><h2 className="text-2xl font-extrabold">Quản lý khóa học</h2><p className="mt-1 text-sm text-slate-500">Chỉnh sửa, duyệt, lưu trữ và xóa khóa học</p></div>
        <button onClick={openCreate} className="flex items-center gap-2 rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-bold text-white"><Plus className="h-4 w-4" />Tạo khóa học</button>
      </div>

      <div className="flex flex-wrap gap-3 rounded-2xl border border-slate-200 bg-white p-3 dark:border-slate-800 dark:bg-slate-900">
        <label className="relative min-w-64 flex-1"><Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" /><input value={search} onChange={(event) => { setSearch(event.target.value); setPage(1); }} placeholder="Tìm theo tên khóa học hoặc giảng viên..." className="w-full rounded-xl border border-slate-200 py-2.5 pl-9 pr-3 text-sm dark:border-slate-700 dark:bg-slate-950" /></label>
        <select value={status} onChange={(event) => { setStatus(event.target.value); setPage(1); }} className="rounded-xl border border-slate-200 px-3 py-2.5 text-sm dark:border-slate-700 dark:bg-slate-950">
          <option value="">Tất cả trạng thái</option><option value="Draft">Bản nháp</option><option value="PendingReview">Chờ duyệt</option><option value="Published">Đã xuất bản</option><option value="Rejected">Bị từ chối</option><option value="Archived">Lưu trữ</option>
        </select>
      </div>

      {coursesQuery.isLoading ? <div className="h-64 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" /> : (
        <div className="overflow-x-auto rounded-2xl border border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900">
          <table className="w-full min-w-[920px] text-left text-sm">
            <thead className="border-b border-slate-200 text-xs uppercase text-slate-500 dark:border-slate-800"><tr><th className="px-4 py-3">Khóa học</th><th className="px-4 py-3">Giảng viên</th><th className="px-4 py-3">Giá</th><th className="px-4 py-3">Trạng thái</th><th className="px-4 py-3 text-right">Thao tác</th></tr></thead>
            <tbody className="divide-y divide-slate-100 dark:divide-slate-800">
              {(data?.items ?? []).map((course) => {
                const statusInfo = translateCourseStatus(course.status);
                return (
                  <tr key={course.id}>
                    <td className="px-4 py-3"><div className="flex items-center gap-3"><img src={resolveFileUrl(course.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=160&q=70'} alt="" className="h-12 w-16 rounded-lg object-cover" /><div><div className="font-bold">{course.title}</div><div className="mt-1 text-xs text-slate-500">{course.categoryName ?? 'Chưa phân loại'} • {translateLevel(course.level)}</div></div></div></td>
                    <td className="px-4 py-3">{course.instructorName}</td>
                    <td className="px-4 py-3 font-semibold">{formatVnd(course.effectivePrice)}</td>
                    <td className="px-4 py-3"><span className={`rounded-full px-2.5 py-1 text-xs font-bold ${statusInfo.color}`}>{statusInfo.label}</span>{course.isFeatured && <span className="ml-2 text-amber-500">★</span>}</td>
                    <td className="px-4 py-3"><div className="flex justify-end gap-1">
                      <button title="Sửa" onClick={() => openEdit(course)} className="rounded-lg p-2 text-blue-600 hover:bg-blue-50 dark:hover:bg-blue-950"><Edit3 className="h-4 w-4" /></button>
                      <Link title="Quản lý chương và bài học" to={`/admin/courses/${course.id}/content`} className="rounded-lg p-2 text-violet-600 hover:bg-violet-50 dark:hover:bg-violet-950"><ListVideo className="h-4 w-4" /></Link>
                      <button title="Bật/tắt nổi bật" onClick={() => featured.mutate(course.id)} className={`rounded-lg p-2 hover:bg-amber-50 dark:hover:bg-amber-950 ${course.isFeatured ? 'text-amber-500' : 'text-slate-400'}`}><Star className="h-4 w-4" /></button>
                      <button title="Chỉnh trạng thái" onClick={() => openStatusEditor(course)} className="inline-flex items-center gap-1 rounded-lg px-2 py-1 text-xs font-bold text-indigo-700 hover:bg-indigo-50 dark:text-indigo-300 dark:hover:bg-indigo-950"><Settings2 className="h-4 w-4" /><span>Trạng thái</span></button>
                      {course.status === 'PendingReview' && <button onClick={() => approve.mutate(course.id)} className="rounded-lg px-2 py-1 text-xs font-bold text-emerald-700 hover:bg-emerald-50">Duyệt</button>}
                      {course.status === 'PendingReview' && <button onClick={() => handleReject(course)} className="rounded-lg px-2 py-1 text-xs font-bold text-rose-700 hover:bg-rose-50">Từ chối</button>}
                      {course.status !== 'Archived' && <button onClick={() => archive.mutate(course.id)} className="rounded-lg px-2 py-1 text-xs font-bold text-slate-600 hover:bg-slate-100">Lưu trữ</button>}
                      <button title="Xóa" onClick={() => handleDelete(course)} className="rounded-lg p-2 text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950"><Trash2 className="h-4 w-4" /></button>
                    </div></td>
                  </tr>
                );
              })}
            </tbody>
          </table>
          {data?.items.length === 0 && <div className="p-10 text-center text-sm text-slate-500">Không tìm thấy khóa học.</div>}
        </div>
      )}
      {data && data.totalCount > data.pageSize && <div className="flex justify-end gap-2"><button disabled={page <= 1} onClick={() => setPage((value) => value - 1)} className="rounded-lg border px-3 py-2 text-sm disabled:opacity-40">Trước</button><span className="px-2 py-2 text-sm text-slate-500">{page}/{totalPages}</span><button disabled={page >= totalPages} onClick={() => setPage((value) => value + 1)} className="rounded-lg border px-3 py-2 text-sm disabled:opacity-40">Sau</button></div>}

      {(editing || creating) && (
        <div className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto bg-slate-950/60 p-4 sm:p-8" onMouseDown={(event) => { if (event.target === event.currentTarget) { setEditing(null); setCreating(false); } }}>
          <form onSubmit={(event) => { event.preventDefault(); save.mutate(); }} className="w-full max-w-3xl rounded-2xl bg-white p-5 shadow-2xl dark:bg-slate-900">
            <h3 className="text-xl font-extrabold">{editing ? 'Chỉnh sửa khóa học' : 'Tạo khóa học mới'}</h3>
            <div className="mt-5 grid gap-4 sm:grid-cols-2">
              <label className="sm:col-span-2 text-sm font-semibold">Tên khóa học<input required value={form.title} onChange={(event) => setForm({ ...form, title: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Mô tả ngắn<input value={form.shortDescription} onChange={(event) => setForm({ ...form, shortDescription: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Mô tả chi tiết<textarea required rows={4} value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Danh mục<select value={form.categoryId ?? ''} onChange={(event) => setForm({ ...form, categoryId: event.target.value ? Number(event.target.value) : undefined })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950"><option value="">Chưa phân loại</option>{(categoriesQuery.data ?? []).map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></label>
              {creating && <label className="text-sm font-semibold">Giảng viên<select required value={form.instructorId ?? ''} onChange={(event) => setForm({ ...form, instructorId: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950"><option value="">Chọn giảng viên</option>{(instructorsQuery.data?.items ?? []).map((instructor) => <option key={instructor.id} value={instructor.id}>{instructor.fullName}</option>)}</select></label>}
              <label className="text-sm font-semibold">Giá gốc (VND)<input type="number" min="0" value={form.price} onChange={(event) => setForm({ ...form, price: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Giá khuyến mãi<input type="number" min="0" value={form.discountPrice ?? ''} onChange={(event) => setForm({ ...form, discountPrice: event.target.value ? Number(event.target.value) : undefined })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Cấp độ<select value={form.level} onChange={(event) => setForm({ ...form, level: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950"><option value={0}>Mọi trình độ</option><option value={1}>Cơ bản</option><option value={2}>Trung cấp</option><option value={3}>Nâng cao</option></select></label>
              <label className="text-sm font-semibold">Ngôn ngữ<input value={form.language} onChange={(event) => setForm({ ...form, language: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Ảnh thumbnail (URL)<input value={form.thumbnailUrl} onChange={(event) => setForm({ ...form, thumbnailUrl: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Video giới thiệu (URL)<input value={form.previewVideoUrl} onChange={(event) => setForm({ ...form, previewVideoUrl: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Yêu cầu đầu vào<textarea rows={2} value={form.requirements} onChange={(event) => setForm({ ...form, requirements: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Mục tiêu học tập<textarea rows={2} value={form.learningObjectives} onChange={(event) => setForm({ ...form, learningObjectives: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
            </div>
            <div className="mt-6 flex justify-end gap-3"><button type="button" onClick={() => { setEditing(null); setCreating(false); }} className="rounded-xl border px-4 py-2.5 text-sm font-bold">Hủy</button><button disabled={save.isPending} className="rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">{save.isPending ? 'Đang lưu...' : 'Lưu khóa học'}</button></div>
          </form>
        </div>
      )}
      {statusEditing && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-950/60 p-4" onMouseDown={(event) => { if (event.target === event.currentTarget) setStatusEditing(null); }}>
          <form onSubmit={(event) => { event.preventDefault(); changeStatus.mutate(); }} className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-2xl dark:bg-slate-900">
            <h3 className="text-xl font-extrabold">Chỉnh trạng thái khóa học</h3>
            <p className="mt-1 truncate text-sm text-slate-500">{statusEditing.title}</p>
            <label className="mt-5 block text-sm font-semibold">Trạng thái mới
              <select required value={nextStatus} onChange={(event) => setNextStatus(event.target.value)} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950">
                <option value="Draft">Bản nháp</option>
                <option value="PendingReview">Chờ duyệt</option>
                <option value="Published">Đã xuất bản</option>
                <option value="Rejected">Bị từ chối</option>
                <option value="Archived">Lưu trữ</option>
              </select>
            </label>
            {nextStatus === 'Rejected' && <label className="mt-4 block text-sm font-semibold">Lý do từ chối<textarea required maxLength={1000} rows={3} value={statusReason} onChange={(event) => setStatusReason(event.target.value)} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>}
            <div className="mt-6 flex justify-end gap-3">
              <button type="button" onClick={() => setStatusEditing(null)} className="rounded-xl border px-4 py-2.5 text-sm font-bold dark:border-slate-700">Hủy</button>
              <button disabled={changeStatus.isPending || nextStatus === statusEditing.status} className="rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white disabled:opacity-50">{changeStatus.isPending ? 'Đang lưu...' : 'Cập nhật trạng thái'}</button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
}
