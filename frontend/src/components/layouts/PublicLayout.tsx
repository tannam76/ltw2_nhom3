import React, { useState } from 'react';
import { Link, Outlet, useNavigate } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import {
  Award,
  Bell,
  BookOpen,
  GraduationCap,
  Heart,
  LayoutDashboard,
  LogOut,
  Menu,
  Moon,
  Search,
  ShoppingCart,
  Sun,
  User as UserIcon,
  X,
} from 'lucide-react';
import { useAuth } from '../../contexts/AuthContext';
import { useTheme } from '../../contexts/ThemeContext';
import { api, resolveFileUrl } from '../../lib/api';
import type { Cart, NotificationItem } from '../../types';

export function PublicLayout() {
  const { user, isAuthenticated, logout } = useAuth();
  const { theme, toggleTheme } = useTheme();
  const navigate = useNavigate();
  const [searchTerm, setSearchTerm] = useState('');
  const [mobileOpen, setMobileOpen] = useState(false);
  const [userMenuOpen, setUserMenuOpen] = useState(false);

  const { data: cart } = useQuery({
    queryKey: ['cart'],
    queryFn: async () => (await api.get<Cart>('/cart')).data,
    enabled: isAuthenticated,
  });

  const { data: notifData } = useQuery({
    queryKey: ['notifications'],
    queryFn: async () => (await api.get<{ unreadCount: number; items: NotificationItem[] }>('/notifications')).data,
    enabled: isAuthenticated,
  });

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    navigate(`/courses?search=${encodeURIComponent(searchTerm.trim())}`);
    setMobileOpen(false);
  };

  const handleLogout = async () => {
    await logout();
    setUserMenuOpen(false);
    navigate('/');
  };

  const dashboardPath =
    user?.role === 'Admin'
      ? '/admin'
      : user?.role === 'Instructor'
        ? '/instructor'
        : '/student';

  return (
    <div className="flex min-h-screen flex-col bg-slate-50 text-slate-900 dark:bg-slate-950 dark:text-slate-100">
      <header className="sticky top-0 z-40 border-b border-slate-200/80 bg-white/90 backdrop-blur-md dark:border-slate-800 dark:bg-slate-950/90">
        <div className="mx-auto flex h-16 max-w-7xl items-center justify-between gap-4 px-4 sm:px-6 lg:px-8">
          <div className="flex items-center gap-6">
            <Link to="/" className="flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-gradient-to-br from-blue-800 to-violet-600 text-white shadow-sm">
                <GraduationCap className="h-5 w-5" />
              </div>
              <span className="text-lg font-extrabold tracking-tight text-blue-900 dark:text-white">
                EduPro<span className="text-violet-600 dark:text-violet-400">LMS</span>
              </span>
            </Link>

            <nav className="hidden items-center gap-5 text-sm font-semibold text-slate-600 md:flex dark:text-slate-300">
              <Link to="/courses" className="hover:text-blue-700 dark:hover:text-blue-400">
                Khóa học
              </Link>
              <Link to="/verify-certificate" className="hover:text-blue-700 dark:hover:text-blue-400">
                Xác minh chứng chỉ
              </Link>
              {isAuthenticated && (
                <Link to={dashboardPath} className="text-blue-700 hover:text-blue-800 dark:text-blue-400">
                  {user?.role === 'Admin'
                    ? 'Quản trị Admin'
                    : user?.role === 'Instructor'
                      ? 'Kênh Giảng viên'
                      : 'Góc học tập'}
                </Link>
              )}
            </nav>
          </div>

          <form onSubmit={handleSearch} className="hidden max-w-md flex-1 lg:flex">
            <div className="relative w-full">
              <Search className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder="Tìm kiếm khóa học, kỹ năng, giảng viên..."
                className="w-full rounded-full border border-slate-200 bg-slate-100/80 py-2 pr-4 pl-10 text-sm outline-none transition focus:border-blue-600 focus:bg-white dark:border-slate-800 dark:bg-slate-900 dark:focus:bg-slate-900"
              />
            </div>
          </form>

          <div className="flex items-center gap-2 sm:gap-3">
            <button
              onClick={toggleTheme}
              className="rounded-xl p-2 text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
              aria-label="Chuyển chế độ sáng/tối"
              title="Chế độ sáng / tối"
            >
              {theme === 'dark' ? <Sun className="h-5 w-5 text-amber-400" /> : <Moon className="h-5 w-5" />}
            </button>

            {isAuthenticated && (
              <>
                <Link
                  to="/student/wishlist"
                  className="hidden rounded-xl p-2 text-slate-600 hover:bg-slate-100 sm:inline-flex dark:text-slate-300 dark:hover:bg-slate-800"
                  title="Danh sách yêu thích"
                >
                  <Heart className="h-5 w-5" />
                </Link>
                <Link
                  to="/cart"
                  className="relative rounded-xl p-2 text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
                  title="Giỏ hàng"
                >
                  <ShoppingCart className="h-5 w-5" />
                  {(cart?.items?.length ?? 0) > 0 && (
                    <span className="absolute -top-0.5 -right-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-violet-600 px-1 text-[10px] font-bold text-white">
                      {cart!.items.length}
                    </span>
                  )}
                </Link>
                <Link
                  to="/student/notifications"
                  className="relative rounded-xl p-2 text-slate-600 hover:bg-slate-100 dark:text-slate-300 dark:hover:bg-slate-800"
                  title="Thông báo"
                >
                  <Bell className="h-5 w-5" />
                  {(notifData?.unreadCount ?? 0) > 0 && (
                    <span className="absolute -top-0.5 -right-0.5 flex h-4 min-w-4 items-center justify-center rounded-full bg-rose-600 px-1 text-[10px] font-bold text-white">
                      {notifData!.unreadCount}
                    </span>
                  )}
                </Link>
              </>
            )}

            {isAuthenticated && user ? (
              <div className="relative">
                <button
                  onClick={() => setUserMenuOpen(!userMenuOpen)}
                  className="flex items-center gap-2 rounded-full border border-slate-200 bg-white py-1 pr-3 pl-1 text-sm font-semibold hover:border-blue-400 dark:border-slate-800 dark:bg-slate-900"
                >
                  <img
                    src={resolveFileUrl(user.avatarUrl) || `https://api.dicebear.com/9.x/avataaars/svg?seed=${user.email}`}
                    alt={user.fullName}
                    className="h-7 w-7 rounded-full object-cover"
                  />
                  <span className="hidden max-w-28 truncate sm:inline">{user.fullName}</span>
                </button>

                {userMenuOpen && (
                  <div className="absolute right-0 mt-2 w-60 rounded-2xl border border-slate-200 bg-white p-2 shadow-xl dark:border-slate-800 dark:bg-slate-900">
                    <div className="border-b border-slate-100 px-3 py-2 dark:border-slate-800">
                      <p className="truncate text-sm font-bold">{user.fullName}</p>
                      <p className="truncate text-xs text-slate-500">{user.email}</p>
                      <span className="mt-1 inline-block rounded-md bg-blue-50 px-2 py-0.5 text-[11px] font-semibold text-blue-700 dark:bg-blue-950 dark:text-blue-300">
                        {user.role}
                      </span>
                    </div>
                    <div className="mt-1 space-y-1">
                      <Link
                        to={dashboardPath}
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 rounded-xl px-3 py-2 text-sm font-medium hover:bg-slate-100 dark:hover:bg-slate-800"
                      >
                        <LayoutDashboard className="h-4 w-4 text-blue-600" />
                        Bảng điều khiển
                      </Link>
                      <Link
                        to="/student/courses"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 rounded-xl px-3 py-2 text-sm font-medium hover:bg-slate-100 dark:hover:bg-slate-800"
                      >
                        <BookOpen className="h-4 w-4 text-violet-600" />
                        Khóa học của tôi
                      </Link>
                      <Link
                        to="/student/certificates"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 rounded-xl px-3 py-2 text-sm font-medium hover:bg-slate-100 dark:hover:bg-slate-800"
                      >
                        <Award className="h-4 w-4 text-amber-500" />
                        Chứng chỉ của tôi
                      </Link>
                      <Link
                        to="/profile"
                        onClick={() => setUserMenuOpen(false)}
                        className="flex items-center gap-2.5 rounded-xl px-3 py-2 text-sm font-medium hover:bg-slate-100 dark:hover:bg-slate-800"
                      >
                        <UserIcon className="h-4 w-4 text-slate-500" />
                        Hồ sơ cá nhân
                      </Link>
                      <button
                        onClick={handleLogout}
                        className="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-sm font-medium text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/40"
                      >
                        <LogOut className="h-4 w-4" />
                        Đăng xuất
                      </button>
                    </div>
                  </div>
                )}
              </div>
            ) : (
              <div className="hidden items-center gap-2 sm:flex">
                <Link
                  to="/login"
                  className="rounded-xl px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-100 dark:text-slate-200 dark:hover:bg-slate-800"
                >
                  Đăng nhập
                </Link>
                <Link
                  to="/register"
                  className="rounded-xl bg-gradient-to-r from-blue-700 to-violet-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:opacity-95"
                >
                  Đăng ký
                </Link>
              </div>
            )}

            <button
              onClick={() => setMobileOpen(!mobileOpen)}
              className="rounded-xl p-2 text-slate-600 md:hidden dark:text-slate-300"
              aria-label="Mở menu"
            >
              {mobileOpen ? <X className="h-6 w-6" /> : <Menu className="h-6 w-6" />}
            </button>
          </div>
        </div>

        {mobileOpen && (
          <div className="border-t border-slate-200 bg-white p-4 md:hidden dark:border-slate-800 dark:bg-slate-950">
            <form onSubmit={handleSearch} className="mb-4">
              <input
                type="text"
                value={searchTerm}
                onChange={(e) => setSearchTerm(e.target.value)}
                placeholder="Tìm kiếm khóa học..."
                className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-2 text-sm dark:border-slate-800 dark:bg-slate-900"
              />
            </form>
            <div className="flex flex-col gap-2 text-sm font-semibold">
              <Link to="/courses" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 hover:bg-slate-100 dark:hover:bg-slate-800">
                Danh sách khóa học
              </Link>
              <Link to="/verify-certificate" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 hover:bg-slate-100 dark:hover:bg-slate-800">
                Xác minh chứng chỉ
              </Link>
              {!isAuthenticated && (
                <>
                  <Link to="/login" onClick={() => setMobileOpen(false)} className="rounded-lg px-3 py-2 text-blue-700">
                    Đăng nhập
                  </Link>
                  <Link to="/register" onClick={() => setMobileOpen(false)} className="rounded-lg bg-blue-700 px-3 py-2 text-center text-white">
                    Đăng ký ngay
                  </Link>
                </>
              )}
            </div>
          </div>
        )}
      </header>

      <main className="flex-1">
        <Outlet />
      </main>

      <footer className="border-t border-slate-200 bg-slate-900 text-slate-300 dark:border-slate-800">
        <div className="mx-auto grid max-w-7xl grid-cols-1 gap-8 px-4 py-12 sm:grid-cols-2 sm:px-6 lg:grid-cols-4 lg:px-8">
          <div>
            <div className="flex items-center gap-2">
              <GraduationCap className="h-6 w-6 text-blue-400" />
              <span className="text-lg font-extrabold text-white">EduPro LMS</span>
            </div>
            <p className="mt-3 text-sm leading-relaxed text-slate-400">
              Hệ thống quản lý khóa học trực tuyến chuẩn doanh nghiệp. Học tập linh hoạt, kiểm tra trực tuyến và cấp chứng chỉ xác minh minh bạch.
            </p>
          </div>
          <div>
            <h4 className="text-sm font-bold tracking-wider text-white uppercase">Khám phá</h4>
            <ul className="mt-3 space-y-2 text-sm text-slate-400">
              <li><Link to="/courses" className="hover:text-white">Tất cả khóa học</Link></li>
              <li><Link to="/courses?isFree=true" className="hover:text-white">Khóa học miễn phí</Link></li>
              <li><Link to="/verify-certificate" className="hover:text-white">Xác minh chứng chỉ</Link></li>
            </ul>
          </div>
          <div>
            <h4 className="text-sm font-bold tracking-wider text-white uppercase">Tài khoản</h4>
            <ul className="mt-3 space-y-2 text-sm text-slate-400">
              <li><Link to="/login" className="hover:text-white">Đăng nhập</Link></li>
              <li><Link to="/register" className="hover:text-white">Đăng ký học viên</Link></li>
              <li><Link to="/student" className="hover:text-white">Góc học tập</Link></li>
            </ul>
          </div>
          <div>
            <h4 className="text-sm font-bold tracking-wider text-white uppercase">Liên hệ</h4>
            <ul className="mt-3 space-y-2 text-sm text-slate-400">
              <li>Email: support@coursemanagement.vn</li>
              <li>Đồ án LTW2 — Nhóm 3</li>
              <li>ASP.NET Core 10 + React + SQL Server</li>
            </ul>
          </div>
        </div>
        <div className="border-t border-slate-800 py-5 text-center text-xs text-slate-500">
          © {new Date().getFullYear()} EduPro Academy — CourseManagement LMS. All rights reserved.
        </div>
      </footer>
    </div>
  );
}
