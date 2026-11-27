import { useSearchParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { Filter, RotateCcw, Search } from 'lucide-react';
import { api } from '../lib/api';
import type { Category, Course, PagedResult } from '../types';
import { CourseCard } from '../components/CourseCard';
import { Breadcrumb, CardSkeletonGrid, EmptyState, ErrorState, Pagination } from '../components/ui/CommonUI';

export function CoursesPage() {
  const [searchParams, setSearchParams] = useSearchParams();

  const pageNumber = Number(searchParams.get('pageNumber') || '1');
  const search = searchParams.get('search') || '';
  const categoryId = searchParams.get('categoryId') || '';
  const isFree = searchParams.get('isFree') || '';
  const level = searchParams.get('level') || '';
  const minRating = searchParams.get('minRating') || '';
  const sortBy = searchParams.get('sortBy') || 'newest';

  const { data: categories } = useQuery({
    queryKey: ['categories'],
    queryFn: async () => (await api.get<Category[]>('/categories')).data,
  });

  const { data, isLoading, isError, refetch } = useQuery({
    queryKey: ['courses', pageNumber, search, categoryId, isFree, level, minRating, sortBy],
    queryFn: async () => {
      const params: Record<string, string | number> = { pageNumber, pageSize: 12, sortBy };
      if (search) params.search = search;
      if (categoryId) params.categoryId = categoryId;
      if (isFree) params.isFree = isFree;
      if (level) params.level = level;
      if (minRating) params.minRating = minRating;
      return (await api.get<PagedResult<Course>>('/courses', { params })).data;
    },
  });

  const updateFilter = (key: string, value: string) => {
    const next = new URLSearchParams(searchParams);
    if (value) next.set(key, value);
    else next.delete(key);
    next.set('pageNumber', '1');
    setSearchParams(next);
  };

  const resetFilters = () => {
    setSearchParams({});
  };

  return (
    <div className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
      <Breadcrumb items={[{ label: 'Trang chủ', to: '/' }, { label: 'Khóa học' }]} />

      <div className="mb-6 flex flex-col justify-between gap-4 sm:flex-row sm:items-end">
        <div>
          <h1 className="text-3xl font-extrabold text-slate-900 dark:text-white">Khám phá khóa học</h1>
          <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">
            Tìm thấy {data?.totalCount ?? 0} khóa học phù hợp
          </p>
        </div>
        <div className="flex items-center gap-3">
          <select
            value={sortBy}
            onChange={(e) => updateFilter('sortBy', e.target.value)}
            className="rounded-xl border border-slate-200 bg-white px-3.5 py-2 text-sm font-medium outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-900"
          >
            <option value="newest">Mới nhất</option>
            <option value="popular">Phổ biến nhất</option>
            <option value="rating">Đánh giá cao nhất</option>
            <option value="price_asc">Giá: Thấp đến cao</option>
            <option value="price_desc">Giá: Cao đến thấp</option>
          </select>
        </div>
      </div>

      {/* Filter Bar */}
      <div className="mb-8 rounded-2xl border border-slate-200 bg-white p-4 shadow-xs dark:border-slate-800 dark:bg-slate-900">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-6">
          <div className="relative lg:col-span-2">
            <Search className="absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-slate-400" />
            <input
              type="text"
              value={search}
              onChange={(e) => updateFilter('search', e.target.value)}
              placeholder="Tìm theo tên khóa học, giảng viên..."
              className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2 pr-3 pl-9 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
            />
          </div>

          <select
            value={categoryId}
            onChange={(e) => updateFilter('categoryId', e.target.value)}
            className="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
          >
            <option value="">Tất cả danh mục</option>
            {(categories ?? []).map((cat) => (
              <option key={cat.id} value={cat.id}>
                {cat.name}
              </option>
            ))}
          </select>

          <select
            value={isFree}
            onChange={(e) => updateFilter('isFree', e.target.value)}
            className="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
          >
            <option value="">Mọi mức giá</option>
            <option value="true">Miễn phí</option>
            <option value="false">Trả phí</option>
          </select>

          <select
            value={level}
            onChange={(e) => updateFilter('level', e.target.value)}
            className="rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
          >
            <option value="">Tất cả trình độ</option>
            <option value="Beginner">Cơ bản</option>
            <option value="Intermediate">Trung cấp</option>
            <option value="Advanced">Nâng cao</option>
            <option value="AllLevels">Mọi trình độ</option>
          </select>

          <div className="flex gap-2">
            <select
              value={minRating}
              onChange={(e) => updateFilter('minRating', e.target.value)}
              className="w-full rounded-xl border border-slate-200 bg-slate-50 px-3 py-2 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
            >
              <option value="">Đánh giá</option>
              <option value="4.5">Từ 4.5 ★</option>
              <option value="4">Từ 4.0 ★</option>
              <option value="3">Từ 3.0 ★</option>
            </select>
            <button
              onClick={resetFilters}
              title="Đặt lại bộ lọc"
              className="rounded-xl border border-slate-200 px-3 py-2 text-slate-600 hover:bg-slate-100 dark:border-slate-800 dark:text-slate-300 dark:hover:bg-slate-800"
            >
              <RotateCcw className="h-4 w-4" />
            </button>
          </div>
        </div>
      </div>

      {isLoading ? (
        <CardSkeletonGrid count={8} />
      ) : isError ? (
        <ErrorState message="Không thể tải danh sách khóa học." onRetry={() => void refetch()} />
      ) : (data?.items.length ?? 0) === 0 ? (
        <EmptyState
          icon={<Filter className="h-6 w-6" />}
          title="Không tìm thấy khóa học phù hợp"
          description="Hãy thử thay đổi từ khóa tìm kiếm hoặc xóa bớt bộ lọc."
          action={
            <button
              onClick={resetFilters}
              className="rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-semibold text-white hover:bg-blue-800"
            >
              Xem tất cả khóa học
            </button>
          }
        />
      ) : (
        <>
          <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
            {data!.items.map((course) => (
              <CourseCard key={course.id} course={course} />
            ))}
          </div>
          <Pagination
            pageNumber={data!.pageNumber}
            totalPages={data!.totalPages}
            onPageChange={(p) => {
              const next = new URLSearchParams(searchParams);
              next.set('pageNumber', String(p));
              setSearchParams(next);
            }}
          />
        </>
      )}
    </div>
  );
}
