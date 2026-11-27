import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { CheckCircle2, ChevronDown, ChevronUp, FileText, PlayCircle } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api, resolveFileUrl } from '../lib/api';
import { formatDuration, getErrorMessage } from '../lib/format';
import { useToast } from '../contexts/ToastContext';
import type { CourseDetail, Lesson, Quiz } from '../types';
import { getYouTubeEmbedUrl } from '../lib/video';

interface ProgressData {
  percent: number;
  lessons: Array<{ id: number; title: string; order: number; isCompleted: boolean; lastPositionSeconds: number }>;
}

export function LearnPage() {
  const { courseId } = useParams<{ courseId: string }>();
  const id = Number(courseId);
  const toast = useToast();
  const queryClient = useQueryClient();
  const [selectedLessonId, setSelectedLessonId] = useState<number | null>(null);
  const [openSections, setOpenSections] = useState<Record<number, boolean>>({});

  const courseQuery = useQuery({
    queryKey: ['learn-course', id],
    queryFn: async () => (await api.get<CourseDetail>(`/courses/${id}`)).data,
  });
  const lessonsQuery = useQuery({
    queryKey: ['learn-lessons', id],
    queryFn: async () => (await api.get<Lesson[]>('/lessons', { params: { courseId: id } })).data,
  });
  const progressQuery = useQuery({
    queryKey: ['learn-progress', id],
    queryFn: async () => (await api.get<ProgressData>('/progress', { params: { courseId: id } })).data,
  });

  useEffect(() => {
    if (selectedLessonId === null) {
      const firstLesson = lessonsQuery.data?.[0];
      if (firstLesson) setSelectedLessonId(firstLesson.id);
    }
  }, [lessonsQuery.data, selectedLessonId]);

  const lessonQuery = useQuery({
    queryKey: ['lesson', selectedLessonId],
    queryFn: async () => (await api.get<Lesson>(`/lessons/${selectedLessonId}`, { params: { includeQuestions: true } })).data,
    enabled: selectedLessonId !== null,
  });
  const quizzesQuery = useQuery({
    queryKey: ['lesson-quizzes', selectedLessonId],
    queryFn: async () => (await api.get<Quiz[]>('/quizzes', { params: { lessonId: selectedLessonId } })).data,
    enabled: selectedLessonId !== null,
  });

  const completeMutation = useMutation({
    mutationFn: async () => api.post('/progress/complete', { lessonId: selectedLessonId }),
    onSuccess: async () => {
      toast.success('Đã đánh dấu hoàn thành bài học.');
      await queryClient.invalidateQueries({ queryKey: ['learn-progress', id] });
      await queryClient.invalidateQueries({ queryKey: ['course-detail', String(id)] });
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });
  const issueCertificate = useMutation({
    mutationFn: async () => api.post(`/certificates/issue/${id}`),
    onSuccess: () => toast.success('Chúc mừng! Chứng chỉ đã được cấp.'),
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  if (courseQuery.isLoading || lessonsQuery.isLoading) return <div className="min-h-screen p-8"><div className="h-64 animate-pulse rounded-2xl bg-slate-200" /></div>;
  const course = courseQuery.data;
  const lesson = lessonQuery.data;
  const completedIds = new Set((progressQuery.data?.lessons ?? []).filter((item) => item.isCompleted).map((item) => item.id));

  return (
    <main className="min-h-screen bg-slate-950 text-white">
      <header className="flex h-16 items-center justify-between border-b border-slate-800 px-4">
        <Link to="/" className="truncate text-sm font-bold text-white">← {course?.title}</Link>
        <div className="flex items-center gap-3"><span className="text-xs text-slate-400">{progressQuery.data?.percent ?? 0}%</span><Link to="/student/courses" className="rounded-lg border border-slate-700 px-3 py-1.5 text-xs">Khóa học của tôi</Link></div>
      </header>
      <div className="grid min-h-[calc(100vh-4rem)] grid-cols-1 lg:grid-cols-[1fr_360px]">
        <section className="min-w-0 border-r border-slate-800 p-4 sm:p-6">
          <div className="mx-auto max-w-5xl">
            {lesson?.videoUrl ? (
              getYouTubeEmbedUrl(lesson.videoUrl) ? (
                <iframe
                  key={lesson.videoUrl}
                  src={getYouTubeEmbedUrl(lesson.videoUrl) ?? undefined}
                  title={lesson.title}
                  className="aspect-video w-full rounded-2xl bg-black"
                  allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture; web-share"
                  referrerPolicy="strict-origin-when-cross-origin"
                  allowFullScreen
                />
              ) : (
                <video key={lesson.videoUrl} controls className="aspect-video w-full rounded-2xl bg-black" src={resolveFileUrl(lesson.videoUrl)} onPause={(event) => {
                  const video = event.currentTarget;
                  void api.post('/progress/video-position', { lessonId: lesson.id, positionSeconds: Math.floor(video.currentTime), watchedSeconds: Math.floor(video.currentTime) }).catch(() => undefined);
                }} />
              )
            ) : (
              <div className="flex aspect-video items-center justify-center rounded-2xl border border-slate-800 bg-slate-900"><div className="text-center"><PlayCircle className="mx-auto h-14 w-14 text-slate-600" /><p className="mt-3 text-sm text-slate-400">Bài học không có video</p></div></div>
            )}
            <div className="mt-6 rounded-2xl border border-slate-800 bg-slate-900 p-5">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div><div className="text-xs text-blue-400">Bài học {lesson?.order}</div><h1 className="mt-1 text-xl font-extrabold">{lesson?.title}</h1></div>
                {lesson && <button onClick={() => completeMutation.mutate()} disabled={completeMutation.isPending || completedIds.has(lesson.id)} className="flex items-center gap-2 rounded-xl bg-emerald-600 px-4 py-2 text-sm font-bold disabled:opacity-60"><CheckCircle2 className="h-4 w-4" />{completedIds.has(lesson.id) ? 'Đã hoàn thành' : 'Hoàn thành'}</button>}
              </div>
              {lesson?.content && <div className="mt-5 whitespace-pre-line text-sm leading-relaxed text-slate-300">{lesson.content}</div>}
              {(lesson?.resources ?? []).length > 0 && <div className="mt-5 space-y-2"><div className="text-sm font-bold">Tài liệu</div>{lesson!.resources.map((resource) => <a key={resource.id} href={resolveFileUrl(resource.fileUrl)} target="_blank" rel="noreferrer" className="flex items-center gap-2 rounded-xl border border-slate-700 px-3 py-2 text-sm text-blue-300"><FileText className="h-4 w-4" />{resource.title}</a>)}</div>}
              {(quizzesQuery.data ?? []).length > 0 && <div className="mt-5 rounded-xl border border-violet-800 p-4"><div className="font-bold">Bài kiểm tra</div>{quizzesQuery.data!.map((quiz) => <button key={quiz.id} onClick={async () => {
                try {
                  const attempt = await api.post(`/quizzes/${quiz.id}/start`);
                  toast.info(`Đã bắt đầu: ${quiz.title} (ID lượt làm ${attempt.data.id})`);
                } catch (err) { toast.error(getErrorMessage(err)); }
              }} className="mt-3 rounded-lg bg-violet-600 px-3 py-2 text-sm font-bold">{quiz.title}</button>)}</div>}
              {(progressQuery.data?.percent ?? 0) >= 100 && <button onClick={() => issueCertificate.mutate()} className="mt-5 rounded-xl border border-amber-500 px-4 py-2 text-sm font-bold text-amber-300">Nhận chứng chỉ</button>}
            </div>
          </div>
        </section>
        <aside className="overflow-y-auto bg-slate-900 p-4 lg:h-[calc(100vh-4rem)]">
          <h2 className="font-bold">Nội dung khóa học</h2>
          <div className="mt-4 space-y-2">
            {(course?.sections ?? []).map((section, index) => (
              <div key={section.id || index} className="overflow-hidden rounded-xl border border-slate-800">
                <button onClick={() => setOpenSections((prev) => ({ ...prev, [index]: !prev[index] }))} className="flex w-full items-center justify-between px-3 py-3 text-left text-sm font-bold"><span>{section.title}</span>{openSections[index] ? <ChevronUp className="h-4 w-4" /> : <ChevronDown className="h-4 w-4" />}</button>
                {(openSections[index] ?? index === 0) && <div className="divide-y divide-slate-800">{section.lessons.map((item) => (
                  <button key={item.id} onClick={() => setSelectedLessonId(item.id)} className={`flex w-full items-center gap-2 px-3 py-2.5 text-left text-xs ${selectedLessonId === item.id ? 'bg-blue-950 text-blue-300' : 'hover:bg-slate-800'}`}>
                    {completedIds.has(item.id) ? <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-400" /> : <PlayCircle className="h-4 w-4 shrink-0 text-slate-500" />}
                    <span className="flex-1">{item.title}</span><span className="text-slate-500">{formatDuration(item.durationSeconds)}</span>
                  </button>
                ))}</div>}
              </div>
            ))}
          </div>
        </aside>
      </div>
    </main>
  );
}
