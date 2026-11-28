import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Edit3, ListVideo, Plus, Search, Send, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useToast } from '../contexts/ToastContext';
import { api, resolveFileUrl } from '../lib/api';
import { formatVnd, getErrorMessage, translateCourseStatus, translateLevel } from '../lib/format';
import type { Course } from '../types';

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

export function InstructorCoursesPage() {
  const toast = useToast();
  const queryClient = useQueryClient();
  const [search, setSearch] = useState('');
  const [status, setStatus] = useState('');
  const [editing, setEditing] = useState<Course | null>(null);
  const [creating, setCreating] = useState(false);
  const [form, setForm] = useState<CourseForm>(emptyForm);

  const coursesQuery = useQuery({
    queryKey: ['instructor-courses', status],
    queryFn: async () => (await api.get<Course[]>('/instructor/courses', { params: { status: status || undefined } })).data,
  });
  const categoriesQuery = useQuery({
    queryKey: ['course-categories'],
    queryFn: async () => (await api.get<Array<{ id: number; name: string }>>('/categories')).data,
  });

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ['instructor-courses'] });
    void queryClient.invalidateQueries({ queryKey: ['instructor-dashboard'] });
  };

  const save = useMutation({
    mutationFn: async () => {
      const payload = {
        ...form,
        thumbnailUrl: form.thumbnailUrl || null,
        previewVideoUrl: form.previewVideoUrl || null,
        discountPrice: form.discountPrice || null,
      };
      if (editing) return api.put(`/courses/${editing.id}`, payload);
      return api.post('/courses', payload);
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

  const submitReview = useMutation({
    mutationFn: (id: number) => api.post(`/courses/${id}/submit-review`),
    onSuccess: () => { toast.success('Đã gửi khóa học để quản trị viên duyệt.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const remove = useMutation({
    mutationFn: (id: number) => api.delete(`/courses/${id}`),
    onSuccess: () => { toast.success('Đã xóa khóa học.'); refresh(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });

  const openCreate = () => {
    setEditing(null);
    setCreating(true);
    setForm(emptyForm);
  };

  const openEdit = (course: Course) => {
    const levels: Record<string, number> = { AllLevels: 0, Beginner: 1, Intermediate: 2, Advanced: 3 };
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
      level: levels[course.level] ?? 1,
      language: course.language,
      requirements: course.requirements ?? '',
      learningObjectives: course.learningObjectives ?? '',
    });
  };

  const filtered = (coursesQuery.data ?? []).filter((course) =>
    course.title.toLowerCase().includes(search.trim().toLowerCase()),
  );

  return (
    <div className="space-y-5">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div><h2 className="text-2xl font-extrabold">Khóa học của tôi</h2><p className="mt-1 text-sm text-slate-500">Tạo khóa học, soạn bài giảng và gửi quản trị viên duyệt</p></div>
        <button onClick={openCreate} className="flex items-center gap-2 rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-bold text-white"><Plus className="h-4 w-4" />Đăng bán khóa học</button>
      </div>

      <div className="flex flex-wrap gap-3 rounded-2xl border border-slate-200 bg-white p-3 dark:border-slate-800 dark:bg-slate-900">
        <label className="relative min-w-64 flex-1"><Search className="absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" /><input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Tìm khóa học..." className="w-full rounded-xl border border-slate-200 py-2.5 pl-9 pr-3 text-sm dark:border-slate-700 dark:bg-slate-950" /></label>
        <select value={status} onChange={(event) => setStatus(event.target.value)} className="rounded-xl border border-slate-200 px-3 py-2.5 text-sm dark:border-slate-700 dark:bg-slate-950">
          <option value="">Tất cả trạng thái</option><option value="Draft">Bản nháp</option><option value="PendingReview">Chờ duyệt</option><option value="Published">Đã xuất bản</option><option value="Rejected">Bị từ chối</option><option value="Archived">Lưu trữ</option>
        </select>
      </div>

      {coursesQuery.isLoading ? <div className="h-64 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" /> : (
        <div className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
          {filtered.map((course) => {
            const statusInfo = translateCourseStatus(course.status);
            const canSubmit = course.status === 'Draft' || course.status === 'Rejected';
            return (
              <article key={course.id} className="overflow-hidden rounded-2xl border border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900">
                <img src={resolveFileUrl(course.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=700&q=75'} alt="" className="h-40 w-full object-cover" />
                <div className="p-4">
                  <div className="flex items-start justify-between gap-3"><h3 className="line-clamp-2 font-bold">{course.title}</h3><span className={`shrink-0 rounded-full px-2 py-1 text-[11px] font-bold ${statusInfo.color}`}>{statusInfo.label}</span></div>
                  <p className="mt-2 line-clamp-2 min-h-10 text-sm text-slate-500">{course.shortDescription || 'Chưa có mô tả ngắn'}</p>
                  {course.rejectionReason && <p className="mt-3 rounded-lg bg-rose-50 p-2 text-xs text-rose-700 dark:bg-rose-950/40">Lý do: {course.rejectionReason}</p>}
                  <div className="mt-3 flex items-center justify-between text-sm"><span className="text-slate-500">{course.categoryName ?? 'Chưa phân loại'} · {translateLevel(course.level)}</span><span className="font-bold text-blue-700 dark:text-blue-400">{formatVnd(course.effectivePrice)}</span></div>
                  <div className="mt-4 flex flex-wrap gap-2 border-t border-slate-100 pt-3 dark:border-slate-800">
                    <button onClick={() => openEdit(course)} className="inline-flex items-center gap-1.5 rounded-lg border px-3 py-2 text-xs font-bold"><Edit3 className="h-3.5 w-3.5" />Sửa</button>
                    <Link to={`/instructor/courses/${course.id}/content`} className="inline-flex items-center gap-1.5 rounded-lg border px-3 py-2 text-xs font-bold text-violet-700"><ListVideo className="h-3.5 w-3.5" />Nội dung</Link>
                    {canSubmit && <button disabled={submitReview.isPending} onClick={() => submitReview.mutate(course.id)} className="inline-flex items-center gap-1.5 rounded-lg bg-amber-600 px-3 py-2 text-xs font-bold text-white"><Send className="h-3.5 w-3.5" />Gửi duyệt</button>}
                    {course.status !== 'Published' && <button onClick={() => { if (window.confirm(`Xóa khóa học "${course.title}"?`)) remove.mutate(course.id); }} title="Xóa" className="ml-auto rounded-lg p-2 text-rose-600 hover:bg-rose-50"><Trash2 className="h-4 w-4" /></button>}
                  </div>
                </div>
              </article>
            );
          })}
          {filtered.length === 0 && <div className="rounded-2xl border border-dashed border-slate-300 p-10 text-center text-sm text-slate-500 md:col-span-2 xl:col-span-3">Chưa có khóa học phù hợp.</div>}
        </div>
      )}

      {(editing || creating) && (
        <div className="fixed inset-0 z-50 flex items-start justify-center overflow-y-auto bg-slate-950/60 p-4 sm:p-8" onMouseDown={(event) => { if (event.target === event.currentTarget) { setEditing(null); setCreating(false); } }}>
          <form onSubmit={(event) => { event.preventDefault(); save.mutate(); }} className="w-full max-w-3xl rounded-2xl bg-white p-5 shadow-2xl dark:bg-slate-900">
            <h3 className="text-xl font-extrabold">{editing ? 'Chỉnh sửa khóa học' : 'Tạo khóa học mới'}</h3>
            <div className="mt-5 grid gap-4 sm:grid-cols-2">
              <label className="sm:col-span-2 text-sm font-semibold">Tên khóa học<input required maxLength={200} value={form.title} onChange={(event) => setForm({ ...form, title: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Mô tả ngắn<input maxLength={500} value={form.shortDescription} onChange={(event) => setForm({ ...form, shortDescription: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Mô tả chi tiết<textarea required maxLength={4000} rows={4} value={form.description} onChange={(event) => setForm({ ...form, description: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Danh mục<select value={form.categoryId ?? ''} onChange={(event) => setForm({ ...form, categoryId: event.target.value ? Number(event.target.value) : undefined })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950"><option value="">Chưa phân loại</option>{(categoriesQuery.data ?? []).map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></label>
              <label className="text-sm font-semibold">Cấp độ<select value={form.level} onChange={(event) => setForm({ ...form, level: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950"><option value={0}>Mọi trình độ</option><option value={1}>Cơ bản</option><option value={2}>Trung cấp</option><option value={3}>Nâng cao</option></select></label>
              <label className="text-sm font-semibold">Giá gốc (VND)<input type="number" min="0" max="100000000" value={form.price} onChange={(event) => setForm({ ...form, price: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Giá khuyến mãi (VND)<input type="number" min="0" max="100000000" value={form.discountPrice ?? ''} onChange={(event) => setForm({ ...form, discountPrice: event.target.value ? Number(event.target.value) : undefined })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Ngôn ngữ<input maxLength={50} value={form.language} onChange={(event) => setForm({ ...form, language: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="text-sm font-semibold">Ảnh bìa (URL)<input maxLength={500} value={form.thumbnailUrl} onChange={(event) => setForm({ ...form, thumbnailUrl: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Video giới thiệu (URL)<input maxLength={500} value={form.previewVideoUrl} onChange={(event) => setForm({ ...form, previewVideoUrl: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Yêu cầu đầu vào<textarea maxLength={2000} rows={2} value={form.requirements} onChange={(event) => setForm({ ...form, requirements: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
              <label className="sm:col-span-2 text-sm font-semibold">Mục tiêu học tập<textarea maxLength={2000} rows={2} value={form.learningObjectives} onChange={(event) => setForm({ ...form, learningObjectives: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 dark:border-slate-700 dark:bg-slate-950" /></label>
            </div>
            <div className="mt-6 flex justify-end gap-3"><button type="button" onClick={() => { setEditing(null); setCreating(false); }} className="rounded-xl border px-4 py-2.5 text-sm font-bold">Hủy</button><button disabled={save.isPending} className="rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">{save.isPending ? 'Đang lưu...' : 'Lưu khóa học'}</button></div>
          </form>
        </div>
      )}
    </div>
  );
}
