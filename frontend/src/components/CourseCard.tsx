import { BookOpen, Clock, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { resolveFileUrl } from '../lib/api';
import { formatMinutes, formatVnd, translateLevel } from '../lib/format';
import type { Course } from '../types';
import { StarRating } from './ui/CommonUI';

export function CourseCard({ course }: { course: Course }) {
  const effectivePrice = course.discountPrice ?? course.price;
  const hasDiscount = course.discountPrice !== null && course.discountPrice !== undefined && course.discountPrice < course.price;

  return (
    <Link
      to={`/courses/${course.id}`}
      className="group flex flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white transition duration-200 hover:-translate-y-1 hover:border-blue-300 hover:shadow-xl dark:border-slate-800 dark:bg-slate-900 dark:hover:border-blue-700"
    >
      <div className="relative aspect-video overflow-hidden bg-slate-100 dark:bg-slate-800">
        <img
          src={
            resolveFileUrl(course.thumbnailUrl) ||
            'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=800&q=80'
          }
          alt={course.title}
          loading="lazy"
          className="h-full w-full object-cover transition duration-300 group-hover:scale-105"
        />
        <div className="absolute top-3 left-3 flex flex-wrap gap-1.5">
          {course.isFeatured && (
            <span className="rounded-lg bg-gradient-to-r from-blue-700 to-violet-600 px-2.5 py-1 text-[11px] font-bold text-white shadow">
              Nổi bật
            </span>
          )}
          <span className="rounded-lg bg-slate-950/75 px-2.5 py-1 text-[11px] font-semibold text-white backdrop-blur-xs">
            {translateLevel(course.level)}
          </span>
        </div>
      </div>

      <div className="flex flex-1 flex-col p-4">
        {course.categoryName && (
          <span className="text-xs font-semibold text-blue-700 dark:text-blue-400">{course.categoryName}</span>
        )}
        <h3 className="mt-1 line-clamp-2 text-base font-bold text-slate-900 group-hover:text-blue-700 dark:text-white dark:group-hover:text-blue-400">
          {course.title}
        </h3>
        <p className="mt-1 text-xs text-slate-500 dark:text-slate-400">{course.instructorName}</p>

        <div className="mt-3 flex flex-wrap items-center gap-3 text-xs text-slate-500 dark:text-slate-400">
          <StarRating rating={course.averageRating} count={course.reviewCount} />
          <span className="inline-flex items-center gap-1">
            <Users className="h-3.5 w-3.5" />
            {course.enrollmentCount}
          </span>
          <span className="inline-flex items-center gap-1">
            <BookOpen className="h-3.5 w-3.5" />
            {course.lessonCount} bài
          </span>
          <span className="inline-flex items-center gap-1">
            <Clock className="h-3.5 w-3.5" />
            {formatMinutes(course.totalDurationMinutes)}
          </span>
        </div>

        <div className="mt-auto flex items-baseline gap-2 border-t border-slate-100 pt-3 dark:border-slate-800">
          <span className="text-lg font-extrabold text-blue-800 dark:text-blue-300">
            {formatVnd(effectivePrice)}
          </span>
          {hasDiscount && (
            <span className="text-xs text-slate-400 line-through">{formatVnd(course.price)}</span>
          )}
        </div>
      </div>
    </Link>
  );
}
