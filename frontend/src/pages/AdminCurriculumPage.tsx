import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowLeft, Edit3, Plus, Save, Trash2, Video } from 'lucide-react';
import { useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useToast } from '../contexts/ToastContext';
import { api } from '../lib/api';
import { formatDuration, getErrorMessage } from '../lib/format';
import { getYouTubeEmbedUrl } from '../lib/video';
import type { CourseDetail, CourseSection, Lesson } from '../types';

interface LessonForm {
  title: string;
  content: string;
  videoUrl: string;
  durationSeconds: number;
  isFreePreview: boolean;
  isPublished: boolean;
}

const emptyLesson: LessonForm = {
  title: '',
  content: '',
  videoUrl: '',
  durationSeconds: 300,
  isFreePreview: false,
  isPublished: true,
};

export function AdminCurriculumPage({ backTo = '/admin/courses', backLabel = 'Quay lại danh sách khóa học' }: { backTo?: string; backLabel?: string } = {}) {
  const { courseId: courseIdParam } = useParams<{ courseId: string }>();
  const courseId = Number(courseIdParam);
  const toast = useToast();
  const queryClient = useQueryClient();
  const [sectionTitle, setSectionTitle] = useState('');
  const [sectionDescription, setSectionDescription] = useState('');
  const [activeSectionId, setActiveSectionId] = useState<number | null>(null);
  const [editingLesson, setEditingLesson] = useState<Lesson | null>(null);
  const [lessonForm, setLessonForm] = useState<LessonForm>(emptyLesson);

  const courseQuery = useQuery({
    queryKey: ['admin-curriculum-course', courseId],
    queryFn: async () => (await api.get<CourseDetail>(`/courses/${courseId}`)).data,
    enabled: Number.isInteger(courseId) && courseId > 0,
  });
  const sectionsQuery = useQuery({
    queryKey: ['admin-curriculum-sections', courseId],
    queryFn: async () => (await api.get<CourseSection[]>('/sections', { params: { courseId } })).data,
    enabled: Number.isInteger(courseId) && courseId > 0,
  });
  const lessonsQuery = useQuery({
    queryKey: ['admin-curriculum-lessons', courseId],
    queryFn: async () => (await api.get<Lesson[]>('/lessons', { params: { courseId } })).data,
    enabled: Number.isInteger(courseId) && courseId > 0,
  });

  const refreshCurriculum = () => {
    void queryClient.invalidateQueries({ queryKey: ['admin-curriculum-sections', courseId] });
    void queryClient.invalidateQueries({ queryKey: ['admin-curriculum-lessons', courseId] });
    void queryClient.invalidateQueries({ queryKey: ['admin-curriculum-course', courseId] });
    void queryClient.invalidateQueries({ queryKey: ['admin-courses'] });
  };

  const addSection = useMutation({
    mutationFn: async () => api.post('/sections', {
      courseId,
      title: sectionTitle,
      description: sectionDescription || null,
    }),
    onSuccess: () => {
      setSectionTitle('');
      setSectionDescription('');
      toast.success('Đã thêm chương học.');
      refreshCurriculum();
    },
    onError: (error) => toast.error(getErrorMessage(error)),
  });

  const saveLesson = useMutation({
    mutationFn: async () => {
      const payload = {
        sectionId: activeSectionId === -1 ? null : activeSectionId,
        title: lessonForm.title,
        content: lessonForm.content || null,
        videoUrl: lessonForm.videoUrl || null,
        durationSeconds: lessonForm.durationSeconds,
        isFreePreview: lessonForm.isFreePreview,
        isPublished: lessonForm.isPublished,
      };
      if (editingLesson) {
        await api.put(`/lessons/${editingLesson.id}`, payload);
      } else {
        await api.post('/lessons', { courseId, ...payload });
      }
    },
    onSuccess: () => {
      setActiveSectionId(null);
      setEditingLesson(null);
      setLessonForm(emptyLesson);
      toast.success(editingLesson ? 'Đã cập nhật bài học.' : 'Đã thêm bài học.');
      refreshCurriculum();
    },
    onError: (error) => toast.error(getErrorMessage(error)),
  });

  const deleteSection = useMutation({
    mutationFn: (id: number) => api.delete(`/sections/${id}`),
    onSuccess: () => { toast.success('Đã xóa chương học.'); refreshCurriculum(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });
  const deleteLesson = useMutation({
    mutationFn: (id: number) => api.delete(`/lessons/${id}`),
    onSuccess: () => { toast.success('Đã xóa bài học.'); refreshCurriculum(); },
    onError: (error) => toast.error(getErrorMessage(error)),
  });

  const startAddLesson = (sectionId: number) => {
    setActiveSectionId(sectionId);
    setEditingLesson(null);
    setLessonForm(emptyLesson);
  };
  const startEditLesson = (lesson: Lesson) => {
    setActiveSectionId(lesson.sectionId ?? -1);
    setEditingLesson(lesson);
    setLessonForm({
      title: lesson.title,
      content: lesson.content ?? '',
      videoUrl: lesson.videoUrl ?? '',
      durationSeconds: lesson.durationSeconds,
      isFreePreview: lesson.isFreePreview,
      isPublished: lesson.isPublished,
    });
  };

  if (courseQuery.isLoading || sectionsQuery.isLoading || lessonsQuery.isLoading) {
    return <div className="h-64 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  }
  if (!courseQuery.data || !sectionsQuery.data || !lessonsQuery.data) {
    return <div className="rounded-2xl border border-slate-200 p-6 dark:border-slate-800">Không thể tải nội dung khóa học. Hãy tải lại trang hoặc kiểm tra quyền quản trị.</div>;
  }

  const sections = sectionsQuery.data;
  const lessons = lessonsQuery.data;

  return (
    <div className="mx-auto max-w-5xl space-y-6">
      <div>
        <Link to={backTo} className="inline-flex items-center gap-2 text-sm font-semibold text-blue-700"><ArrowLeft className="h-4 w-4" />{backLabel}</Link>
        <h1 className="mt-4 text-2xl font-extrabold">Nội dung khóa học</h1>
        <p className="mt-1 text-sm text-slate-500">{courseQuery.data.title} · Thêm chương, bài học và URL video</p>
      </div>

      <form onSubmit={(event) => { event.preventDefault(); addSection.mutate(); }} className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-[1fr_1fr_auto] dark:border-slate-800 dark:bg-slate-900">
        <input required maxLength={200} value={sectionTitle} onChange={(event) => setSectionTitle(event.target.value)} placeholder="Tên chương mới" className="rounded-xl border px-3 py-2.5 text-sm dark:border-slate-700 dark:bg-slate-950" />
        <input maxLength={1000} value={sectionDescription} onChange={(event) => setSectionDescription(event.target.value)} placeholder="Mô tả chương (không bắt buộc)" className="rounded-xl border px-3 py-2.5 text-sm dark:border-slate-700 dark:bg-slate-950" />
        <button disabled={addSection.isPending} className="inline-flex items-center justify-center gap-2 rounded-xl bg-blue-700 px-4 py-2.5 text-sm font-bold text-white disabled:opacity-60"><Plus className="h-4 w-4" />Thêm chương</button>
      </form>

      {sections.length === 0 && <div className="rounded-2xl border border-dashed border-slate-300 p-10 text-center text-sm text-slate-500 dark:border-slate-700">Khóa học chưa có chương nào. Tạo chương trước, sau đó thêm bài học và video vào đó.</div>}

      <div className="space-y-4">
        {sections.map((section) => {
          const sectionLessons = lessons.filter((lesson) => lesson.sectionId === section.id);
          return (
            <section key={section.id} className="overflow-hidden rounded-2xl border border-slate-200 bg-white dark:border-slate-800 dark:bg-slate-900">
              <header className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-100 p-4 dark:border-slate-800">
                <div><h2 className="font-bold">{section.order}. {section.title}</h2>{section.description && <p className="mt-1 text-sm text-slate-500">{section.description}</p>}</div>
                <div className="flex gap-2">
                  <button onClick={() => startAddLesson(section.id)} className="inline-flex items-center gap-1.5 rounded-lg bg-violet-700 px-3 py-2 text-xs font-bold text-white"><Plus className="h-3.5 w-3.5" />Thêm bài học</button>
                  <button onClick={() => { if (window.confirm(`Xóa chương "${section.title}"? Bài học trong chương sẽ vẫn được giữ lại nhưng không còn gắn với chương.`)) deleteSection.mutate(section.id); }} title="Xóa chương" className="rounded-lg p-2 text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950"><Trash2 className="h-4 w-4" /></button>
                </div>
              </header>

              <div className="divide-y divide-slate-100 dark:divide-slate-800">
                {sectionLessons.map((lesson) => (
                  <div key={lesson.id} className="flex flex-wrap items-center justify-between gap-3 px-4 py-3">
                    <div className="flex min-w-0 items-center gap-3">
                      <Video className={`h-4 w-4 shrink-0 ${lesson.videoUrl ? 'text-emerald-500' : 'text-slate-400'}`} />
                      <div className="min-w-0"><div className="truncate text-sm font-semibold">{lesson.order}. {lesson.title}</div><div className="mt-1 text-xs text-slate-500">{formatDuration(lesson.durationSeconds)} · {lesson.videoUrl ? 'Đã có video' : 'Chưa có video'}{lesson.isFreePreview ? ' · Học thử' : ''}{!lesson.isPublished ? ' · Bản nháp' : ''}</div></div>
                    </div>
                    <div className="flex items-center gap-1">
                      {lesson.videoUrl && <a href={lesson.videoUrl} target="_blank" rel="noreferrer" className="rounded-lg px-2 py-1 text-xs font-semibold text-blue-700 hover:bg-blue-50">Mở URL</a>}
                      <button onClick={() => startEditLesson(lesson)} title="Sửa bài học / video" className="rounded-lg p-2 text-blue-600 hover:bg-blue-50 dark:hover:bg-blue-950"><Edit3 className="h-4 w-4" /></button>
                      <button onClick={() => { if (window.confirm(`Xóa bài học "${lesson.title}"?`)) deleteLesson.mutate(lesson.id); }} title="Xóa bài học" className="rounded-lg p-2 text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950"><Trash2 className="h-4 w-4" /></button>
                    </div>
                  </div>
                ))}
                {sectionLessons.length === 0 && <p className="px-4 py-5 text-sm text-slate-500">Chưa có bài học trong chương này.</p>}
              </div>

              {activeSectionId === section.id && (
                <form onSubmit={(event) => { event.preventDefault(); saveLesson.mutate(); }} className="space-y-4 border-t border-blue-100 bg-blue-50/50 p-4 dark:border-blue-950 dark:bg-blue-950/20">
                  <h3 className="font-bold">{editingLesson ? 'Chỉnh sửa bài học' : `Thêm bài học vào “${section.title}”`}</h3>
                  <div className="grid gap-3 sm:grid-cols-2">
                    <label className="text-sm font-semibold">Tên bài học<input required maxLength={200} value={lessonForm.title} onChange={(event) => setLessonForm({ ...lessonForm, title: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
                    <label className="text-sm font-semibold">URL video YouTube hoặc MP4<input maxLength={500} type="url" value={lessonForm.videoUrl} onChange={(event) => setLessonForm({ ...lessonForm, videoUrl: event.target.value })} placeholder="https://www.youtube.com/watch?v=..." className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /><span className="mt-1 block text-xs font-normal text-slate-500">Dán link YouTube hoặc URL video MP4 trực tiếp.</span></label>
                    <label className="text-sm font-semibold">Thời lượng (giây)<input required type="number" min={0} max={86400} value={lessonForm.durationSeconds} onChange={(event) => setLessonForm({ ...lessonForm, durationSeconds: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
                    <div className="flex flex-wrap items-center gap-5 pt-6 text-sm">
                      <label className="flex items-center gap-2"><input type="checkbox" checked={lessonForm.isPublished} onChange={(event) => setLessonForm({ ...lessonForm, isPublished: event.target.checked })} />Đã xuất bản</label>
                      <label className="flex items-center gap-2"><input type="checkbox" checked={lessonForm.isFreePreview} onChange={(event) => setLessonForm({ ...lessonForm, isFreePreview: event.target.checked })} />Cho phép học thử</label>
                    </div>
                    <label className="sm:col-span-2 text-sm font-semibold">Nội dung / ghi chú<textarea rows={4} value={lessonForm.content} onChange={(event) => setLessonForm({ ...lessonForm, content: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
                  </div>
                  {getYouTubeEmbedUrl(lessonForm.videoUrl) && <div className="max-w-2xl overflow-hidden rounded-xl border dark:border-slate-700"><iframe src={getYouTubeEmbedUrl(lessonForm.videoUrl) ?? undefined} title="Xem trước video" className="aspect-video w-full" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerPolicy="strict-origin-when-cross-origin" allowFullScreen /></div>}
                  <div className="flex justify-end gap-2"><button type="button" onClick={() => { setActiveSectionId(null); setEditingLesson(null); }} className="rounded-xl border px-4 py-2 text-sm font-semibold dark:border-slate-700">Hủy</button><button disabled={saveLesson.isPending} className="inline-flex items-center gap-2 rounded-xl bg-blue-700 px-4 py-2 text-sm font-bold text-white disabled:opacity-60"><Save className="h-4 w-4" />{saveLesson.isPending ? 'Đang lưu...' : 'Lưu bài học'}</button></div>
                </form>
              )}
            </section>
          );
        })}
      </div>

      {lessons.some((lesson) => lesson.sectionId == null) && (
        <section className="rounded-2xl border border-amber-200 bg-amber-50/50 dark:border-amber-950 dark:bg-amber-950/20">
          <h2 className="border-b border-amber-100 px-4 py-3 font-bold dark:border-amber-950">Bài học chưa gắn chương</h2>
          {lessons.filter((lesson) => lesson.sectionId == null).map((lesson) => (
            <div key={lesson.id} className="flex items-center justify-between gap-3 px-4 py-3">
              <span className="text-sm">{lesson.title}</span><button onClick={() => startEditLesson(lesson)} className="rounded-lg p-2 text-blue-600"><Edit3 className="h-4 w-4" /></button>
            </div>
          ))}
          {activeSectionId === -1 && (
            <form onSubmit={(event) => { event.preventDefault(); saveLesson.mutate(); }} className="space-y-4 border-t border-amber-100 p-4 dark:border-amber-950">
              <h3 className="font-bold">Chỉnh sửa bài học chưa gắn chương</h3>
              <div className="grid gap-3 sm:grid-cols-2">
                <label className="text-sm font-semibold">Tên bài học<input required maxLength={200} value={lessonForm.title} onChange={(event) => setLessonForm({ ...lessonForm, title: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
                <label className="text-sm font-semibold">URL video YouTube hoặc MP4<input maxLength={500} type="url" value={lessonForm.videoUrl} onChange={(event) => setLessonForm({ ...lessonForm, videoUrl: event.target.value })} placeholder="https://www.youtube.com/watch?v=..." className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
                <label className="text-sm font-semibold">Thời lượng (giây)<input required type="number" min={0} max={86400} value={lessonForm.durationSeconds} onChange={(event) => setLessonForm({ ...lessonForm, durationSeconds: Number(event.target.value) })} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
                <div className="flex flex-wrap items-center gap-5 pt-6 text-sm">
                  <label className="flex items-center gap-2"><input type="checkbox" checked={lessonForm.isPublished} onChange={(event) => setLessonForm({ ...lessonForm, isPublished: event.target.checked })} />Đã xuất bản</label>
                  <label className="flex items-center gap-2"><input type="checkbox" checked={lessonForm.isFreePreview} onChange={(event) => setLessonForm({ ...lessonForm, isFreePreview: event.target.checked })} />Cho phép học thử</label>
                </div>
                <label className="sm:col-span-2 text-sm font-semibold">Nội dung / ghi chú<textarea rows={4} value={lessonForm.content} onChange={(event) => setLessonForm({ ...lessonForm, content: event.target.value })} className="mt-1 w-full rounded-xl border px-3 py-2.5 font-normal dark:border-slate-700 dark:bg-slate-950" /></label>
              </div>
              {getYouTubeEmbedUrl(lessonForm.videoUrl) && <div className="max-w-2xl overflow-hidden rounded-xl border dark:border-slate-700"><iframe src={getYouTubeEmbedUrl(lessonForm.videoUrl) ?? undefined} title="Xem trước video" className="aspect-video w-full" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share" referrerPolicy="strict-origin-when-cross-origin" allowFullScreen /></div>}
              <div className="flex justify-end gap-2"><button type="button" onClick={() => { setActiveSectionId(null); setEditingLesson(null); }} className="rounded-xl border px-4 py-2 text-sm font-semibold dark:border-slate-700">Hủy</button><button disabled={saveLesson.isPending} className="inline-flex items-center gap-2 rounded-xl bg-blue-700 px-4 py-2 text-sm font-bold text-white disabled:opacity-60"><Save className="h-4 w-4" />Lưu bài học</button></div>
            </form>
          )}
        </section>
      )}
    </div>
  );
}
