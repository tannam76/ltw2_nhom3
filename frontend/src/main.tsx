import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import React from 'react';
import ReactDOM from 'react-dom/client';
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { DashboardLayout, type NavItem } from './components/layouts/DashboardLayout';
import { PublicLayout } from './components/layouts/PublicLayout';
import { ProtectedRoute } from './components/ProtectedRoute';
import { AuthProvider } from './contexts/AuthContext';
import { ThemeProvider } from './contexts/ThemeContext';
import { ToastProvider } from './contexts/ToastContext';
import './index.css';
import { ForgotPasswordPage, LoginPage, RegisterPage } from './pages/AuthPages';
import { CourseDetailPage } from './pages/CourseDetailPage';
import { CoursesPage } from './pages/CoursesPage';
import { AdminDashboardPage, InstructorDashboardPage } from './pages/DashboardPages';
import { ForbiddenPage, NotFoundPage, ServerErrorPage } from './pages/ErrorPages';
import { HomePage } from './pages/HomePage';
import { VerifyCertificatePage } from './pages/VerifyCertificatePage';
import { CartPage } from './pages/CommercePages';
import { PaymentResultPage } from './pages/PaymentResultPage';
import { AdminCoursesPage } from './pages/AdminCoursesPage';
import { AdminCurriculumPage } from './pages/AdminCurriculumPage';
import { CertificatesPage, NotificationsPage, ProfilePage, StudentDashboardPage, StudentCoursesPage, WishlistPage } from './pages/StudentPages';
import { LearnPage } from './pages/LearnPage';
import { InstructorCoursesPage } from './pages/InstructorCoursesPage';

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: 1,
      refetchOnWindowFocus: false,
      staleTime: 30_000,
    },
  },
});

ReactDOM.createRoot(document.getElementById('root')!).render(
  <React.StrictMode>
    <QueryClientProvider client={queryClient}>
      <ThemeProvider>
        <AuthProvider>
          <ToastProvider>
            <BrowserRouter>
              <Routes>
                <Route element={<PublicLayout />}>
                  <Route index element={<HomePage />} />
                  <Route path="courses" element={<CoursesPage />} />
                  <Route path="courses/:id" element={<CourseDetailPage />} />
                  <Route path="login" element={<LoginPage />} />
                  <Route path="register" element={<RegisterPage />} />
                  <Route path="forgot-password" element={<ForgotPasswordPage />} />
                  <Route path="verify-certificate" element={<VerifyCertificatePage />} />
                  <Route path="payment/result" element={<PaymentResultPage />} />
                  <Route path="403" element={<ForbiddenPage />} />
                  <Route path="500" element={<ServerErrorPage />} />
                  <Route path="404" element={<NotFoundPage />} />
                  <Route path="*" element={<Navigate to="/404" replace />} />
                </Route>

                <Route
                  path="/student/*"
                  element={<ProtectedRoute allowedRoles={['Student', 'Admin']}><DashboardLayout title="Góc học tập" accentLabel="Student" navItems={[
                    { to: '/student', label: 'Tổng quan', icon: null, end: true },
                    { to: '/student/courses', label: 'Khóa học của tôi', icon: null },
                    { to: '/student/wishlist', label: 'Yêu thích', icon: null },
                    { to: '/student/certificates', label: 'Chứng chỉ', icon: null },
                    { to: '/student/notifications', label: 'Thông báo', icon: null },
                  ] as NavItem[]} /></ProtectedRoute>}
                >
                  <Route index element={<StudentDashboardPage />} />
                  <Route path="courses" element={<StudentCoursesPage />} />
                  <Route path="wishlist" element={<WishlistPage />} />
                  <Route path="certificates" element={<CertificatesPage />} />
                  <Route path="notifications" element={<NotificationsPage />} />
                </Route>
                <Route path="/cart" element={<ProtectedRoute allowedRoles={['Student', 'Instructor', 'Admin']}><CartPage /></ProtectedRoute>} />
                <Route path="/learn/:courseId" element={<ProtectedRoute allowedRoles={['Student', 'Instructor', 'Admin']}><LearnPage /></ProtectedRoute>} />
                <Route path="/profile" element={<ProtectedRoute allowedRoles={['Student', 'Instructor', 'Admin']}><ProfilePage /></ProtectedRoute>} />
                <Route
                  path="/instructor/*"
                  element={
                    <ProtectedRoute allowedRoles={['Instructor', 'Admin']}>
                      <DashboardLayout
                        title="Kênh giảng viên"
                        accentLabel="Instructor"
                        navItems={[
                          { to: '/instructor', label: 'Tổng quan', icon: null, end: true },
                          { to: '/instructor/courses', label: 'Khóa học của tôi', icon: null },
                        ] as NavItem[]}
                      />
                    </ProtectedRoute>
                  }
                >
                  <Route index element={<InstructorDashboardPage />} />
                  <Route path="courses" element={<InstructorCoursesPage />} />
                  <Route path="courses/:courseId/content" element={<AdminCurriculumPage backTo="/instructor/courses" backLabel="Quay lại khóa học của tôi" />} />
                </Route>
                <Route
                  path="/admin/*"
                  element={
                    <ProtectedRoute allowedRoles={['Admin']}>
                      <DashboardLayout
                        title="Quản trị hệ thống"
                        accentLabel="Administrator"
                        navItems={[
                          { to: '/admin', label: 'Tổng quan', icon: null, end: true },
                          { to: '/admin/courses', label: 'Quản lý khóa học', icon: null },
                        ] as NavItem[]}
                      />
                    </ProtectedRoute>
                  }
                >
                  <Route index element={<AdminDashboardPage />} />
                  <Route path="courses" element={<AdminCoursesPage />} />
                  <Route path="courses/:courseId/content" element={<AdminCurriculumPage />} />
                </Route>
              </Routes>
            </BrowserRouter>
          </ToastProvider>
        </AuthProvider>
      </ThemeProvider>
    </QueryClientProvider>
  </React.StrictMode>,
);
