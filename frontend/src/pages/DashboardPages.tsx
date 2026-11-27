import { useQuery } from '@tanstack/react-query';
import { Award, BookOpen, CircleDollarSign, Clock3, Users } from 'lucide-react';
import {
    Area,
    AreaChart,
    Bar,
    BarChart,
    CartesianGrid,
    ResponsiveContainer,
    Tooltip,
    XAxis,
    YAxis,
} from 'recharts';
import { api } from '../lib/api';
import { formatNumber, formatVnd } from '../lib/format';

interface InstructorDashboard {
  totalCourses: number;
  publishedCourses: number;
  pendingCourses: number;
  draftCourses: number;
  totalStudents: number;
  totalEnrollments: number;
  totalRevenue: number;
  averageRating: number;
  revenueChart: Array<{ month: string; revenue: number; enrollments: number }>;
  topCourses: Array<{ id: number; title: string; status: string; enrollmentCount: number; averageRating: number; reviewCount: number; revenue: number }>;
  recentReviews: Array<{ id: number; studentName: string; courseTitle: string; rating: number; comment?: string; createdAt: string }>;
}

interface AdminDashboard {
  totalUsers: number;
  totalStudents: number;
  totalInstructors: number;
  totalCourses: number;
  pendingCourses: number;
  totalOrders: number;
  totalRevenue: number;
  revenueChart: Array<{ month: string; revenue: number; transactions: number }>;
  userGrowthChart: Array<{ month: string; students: number; instructors: number }>;
  recentTransactions: Array<{ id: number; transactionCode: string; orderCode: string; customerName: string; amount: number; status: string; createdAt: string }>;
  topSellingCourses: Array<{ id: number; title: string; instructorName: string; enrollmentCount: number; averageRating: number; effectivePrice: number }>;
}

function StatCard({ icon, label, value, tone }: { icon: React.ReactNode; label: string; value: string; tone: string }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900">
      <div className={`flex h-10 w-10 items-center justify-center rounded-xl ${tone}`}>{icon}</div>
      <div className="mt-4 text-2xl font-extrabold text-slate-950 dark:text-white">{value}</div>
      <div className="mt-1 text-xs font-semibold text-slate-500 dark:text-slate-400">{label}</div>
    </div>
  );
}

export function InstructorDashboardPage() {
  const { data, isLoading } = useQuery({
    queryKey: ['instructor-dashboard'],
    queryFn: async () => (await api.get<InstructorDashboard>('/instructor/dashboard')).data,
  });

  if (isLoading) return <div className="h-32 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  if (!data) return <div className="rounded-2xl border border-slate-200 p-6 dark:border-slate-800">Không thể tải dữ liệu dashboard.</div>;

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-2xl font-extrabold">Tổng quan giảng viên</h2>
        <p className="mt-1 text-sm text-slate-500">Hiệu suất khóa học và doanh thu của bạn</p>
      </div>
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard icon={<BookOpen className="h-5 w-5" />} label="Tổng khóa học" value={formatNumber(data.totalCourses)} tone="bg-blue-50 text-blue-700 dark:bg-blue-950 dark:text-blue-300" />
        <StatCard icon={<Users className="h-5 w-5" />} label="Học viên" value={formatNumber(data.totalStudents)} tone="bg-violet-50 text-violet-700 dark:bg-violet-950 dark:text-violet-300" />
        <StatCard icon={<CircleDollarSign className="h-5 w-5" />} label="Doanh thu" value={formatVnd(data.totalRevenue)} tone="bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300" />
        <StatCard icon={<Award className="h-5 w-5" />} label="Điểm đánh giá" value={String(data.averageRating)} tone="bg-amber-50 text-amber-700 dark:bg-amber-950 dark:text-amber-300" />
      </div>

      <div className="grid gap-6 xl:grid-cols-5">
        <div className="rounded-2xl border border-slate-200 bg-white p-5 xl:col-span-3 dark:border-slate-800 dark:bg-slate-900">
          <h3 className="font-bold">Doanh thu 6 tháng</h3>
          <div className="mt-5 h-72">
            <ResponsiveContainer width="100%" height="100%">
              <AreaChart data={data.revenueChart}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" /><YAxis /><Tooltip /><Area type="monotone" dataKey="revenue" stroke="#2563eb" fill="#93c5fd" /></AreaChart>
            </ResponsiveContainer>
          </div>
        </div>
        <div className="rounded-2xl border border-slate-200 bg-white p-5 xl:col-span-2 dark:border-slate-800 dark:bg-slate-900">
          <h3 className="font-bold">Khóa học hàng đầu</h3>
          <div className="mt-4 space-y-3">
            {data.topCourses.map((course) => (
              <div key={course.id} className="rounded-xl bg-slate-50 p-3 dark:bg-slate-950">
                <div className="truncate text-sm font-bold">{course.title}</div>
                <div className="mt-1 flex justify-between text-xs text-slate-500"><span>{course.enrollmentCount} học viên</span><span>{formatVnd(course.revenue)}</span></div>
              </div>
            ))}
          </div>
        </div>
      </div>
    </div>
  );
}

export function AdminDashboardPage() {
  const { data, isLoading } = useQuery({
    queryKey: ['admin-dashboard'],
    queryFn: async () => (await api.get<AdminDashboard>('/admin/dashboard')).data,
  });

  if (isLoading) return <div className="h-32 animate-pulse rounded-2xl bg-slate-200 dark:bg-slate-800" />;
  if (!data) return <div className="rounded-2xl border border-slate-200 p-6 dark:border-slate-800">Không thể tải dữ liệu dashboard.</div>;

  return (
    <div className="space-y-6">
      <div><h2 className="text-2xl font-extrabold">Tổng quan hệ thống</h2><p className="mt-1 text-sm text-slate-500">Dữ liệu hoạt động thực tế của LMS</p></div>
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <StatCard icon={<Users className="h-5 w-5" />} label="Người dùng" value={formatNumber(data.totalUsers)} tone="bg-blue-50 text-blue-700 dark:bg-blue-950 dark:text-blue-300" />
        <StatCard icon={<BookOpen className="h-5 w-5" />} label="Khóa học" value={formatNumber(data.totalCourses)} tone="bg-violet-50 text-violet-700 dark:bg-violet-950 dark:text-violet-300" />
        <StatCard icon={<Clock3 className="h-5 w-5" />} label="Chờ duyệt" value={formatNumber(data.pendingCourses)} tone="bg-amber-50 text-amber-700 dark:bg-amber-950 dark:text-amber-300" />
        <StatCard icon={<CircleDollarSign className="h-5 w-5" />} label="Doanh thu" value={formatVnd(data.totalRevenue)} tone="bg-emerald-50 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300" />
      </div>
      <div className="grid gap-6 xl:grid-cols-2">
        <div className="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"><h3 className="font-bold">Doanh thu</h3><div className="mt-5 h-72"><ResponsiveContainer width="100%" height="100%"><AreaChart data={data.revenueChart}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" /><YAxis /><Tooltip /><Area type="monotone" dataKey="revenue" stroke="#7c3aed" fill="#c4b5fd" /></AreaChart></ResponsiveContainer></div></div>
        <div className="rounded-2xl border border-slate-200 bg-white p-5 dark:border-slate-800 dark:bg-slate-900"><h3 className="font-bold">Tăng trưởng người dùng</h3><div className="mt-5 h-72"><ResponsiveContainer width="100%" height="100%"><BarChart data={data.userGrowthChart}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" /><YAxis /><Tooltip /><Bar dataKey="students" fill="#2563eb" /><Bar dataKey="instructors" fill="#8b5cf6" /></BarChart></ResponsiveContainer></div></div>
      </div>
    </div>
  );
}
