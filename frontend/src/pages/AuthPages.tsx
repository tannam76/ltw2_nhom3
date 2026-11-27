import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useForm } from 'react-hook-form';
import { GraduationCap, KeyRound, Lock, Mail, User } from 'lucide-react';
import { useAuth } from '../contexts/AuthContext';
import { useToast } from '../contexts/ToastContext';
import { api } from '../lib/api';
import { getErrorMessage } from '../lib/format';

export function LoginPage() {
  const { login } = useAuth();
  const toast = useToast();
  const navigate = useNavigate();
  const location = useLocation();
  const from = (location.state as { from?: string })?.from;

  const {
    register,
    handleSubmit,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<{ email: string; password: string }>();

  const onSubmit = async (values: { email: string; password: string }) => {
    try {
      const user = await login(values.email, values.password);
      toast.success(`Chào mừng trở lại, ${user.fullName}!`);
      if (from) navigate(from, { replace: true });
      else if (user.role === 'Admin') navigate('/admin', { replace: true });
      else if (user.role === 'Instructor') navigate('/instructor', { replace: true });
      else navigate('/student', { replace: true });
    } catch (err) {
      toast.error(getErrorMessage(err));
    }
  };

  const fillDemo = (email: string, password: string) => {
    setValue('email', email);
    setValue('password', password);
  };

  return (
    <div className="flex min-h-[calc(100vh-4rem)] items-center justify-center px-4 py-12">
      <div className="w-full max-w-md rounded-3xl border border-slate-200 bg-white p-8 shadow-xl dark:border-slate-800 dark:bg-slate-900">
        <div className="text-center">
          <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-700 to-violet-600 text-white">
            <GraduationCap className="h-6 w-6" />
          </div>
          <h1 className="mt-4 text-2xl font-extrabold">Đăng nhập hệ thống</h1>
          <p className="mt-1 text-sm text-slate-500 dark:text-slate-400">Tiếp tục hành trình học tập của bạn</p>
        </div>

        <form onSubmit={handleSubmit(onSubmit)} className="mt-6 space-y-4">
          <div>
            <label className="mb-1.5 block text-xs font-bold text-slate-700 uppercase dark:text-slate-300">Email</label>
            <div className="relative">
              <Mail className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="email"
                {...register('email', { required: 'Vui lòng nhập email' })}
                placeholder="email@coursemanagement.vn"
                className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pr-4 pl-10 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
              />
            </div>
            {errors.email && <p className="mt-1 text-xs text-rose-600">{errors.email.message}</p>}
          </div>

          <div>
            <div className="mb-1.5 flex items-center justify-between">
              <label className="text-xs font-bold text-slate-700 uppercase dark:text-slate-300">Mật khẩu</label>
              <Link to="/forgot-password" className="text-xs font-semibold text-blue-700 hover:underline dark:text-blue-400">
                Quên mật khẩu?
              </Link>
            </div>
            <div className="relative">
              <Lock className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="password"
                {...register('password', { required: 'Vui lòng nhập mật khẩu' })}
                placeholder="••••••••"
                className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pr-4 pl-10 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
              />
            </div>
            {errors.password && <p className="mt-1 text-xs text-rose-600">{errors.password.message}</p>}
          </div>

          <button
            type="submit"
            disabled={isSubmitting}
            className="w-full rounded-xl bg-gradient-to-r from-blue-700 to-violet-600 py-3 text-sm font-bold text-white shadow-md hover:opacity-95 disabled:opacity-60"
          >
            {isSubmitting ? 'Đang đăng nhập...' : 'Đăng nhập'}
          </button>
        </form>

        {import.meta.env.DEV && (
          <div className="mt-6 rounded-2xl border border-blue-100 bg-blue-50/70 p-3.5 text-xs dark:border-blue-900/50 dark:bg-blue-950/30">
            <div className="mb-2 font-bold text-blue-900 dark:text-blue-300">Tài khoản demo (Môi trường Dev):</div>
            <div className="flex flex-wrap gap-2">
              <button
                type="button"
                onClick={() => fillDemo('student1@coursemanagement.vn', 'Password123!')}
                className="rounded-lg bg-white px-2.5 py-1 font-semibold text-blue-700 shadow-xs hover:bg-blue-100 dark:bg-slate-900 dark:text-blue-300"
              >
                Học viên
              </button>
              <button
                type="button"
                onClick={() => fillDemo('tuan.tran@coursemanagement.vn', 'Password123!')}
                className="rounded-lg bg-white px-2.5 py-1 font-semibold text-violet-700 shadow-xs hover:bg-violet-100 dark:bg-slate-900 dark:text-violet-300"
              >
                Giảng viên
              </button>
              <button
                type="button"
                onClick={() => fillDemo('admin@coursemanagement.vn', 'Admin@123456')}
                className="rounded-lg bg-white px-2.5 py-1 font-semibold text-rose-700 shadow-xs hover:bg-rose-100 dark:bg-slate-900 dark:text-rose-300"
              >
                Admin
              </button>
            </div>
          </div>
        )}

        <p className="mt-6 text-center text-sm text-slate-500">
          Chưa có tài khoản?{' '}
          <Link to="/register" className="font-bold text-blue-700 hover:underline dark:text-blue-400">
            Đăng ký miễn phí
          </Link>
        </p>
      </div>
    </div>
  );
}

export function RegisterPage() {
  const { register: registerUser } = useAuth();
  const toast = useToast();
  const navigate = useNavigate();

  const {
    register,
    handleSubmit,
    watch,
    formState: { errors, isSubmitting },
  } = useForm<{ fullName: string; email: string; password: string; confirmPassword: string }>();

  const onSubmit = async (values: { fullName: string; email: string; password: string; confirmPassword: string }) => {
    try {
      await registerUser(values.fullName, values.email, values.password, values.confirmPassword);
      toast.success('Đăng ký tài khoản thành công!');
      navigate('/student', { replace: true });
    } catch (err) {
      toast.error(getErrorMessage(err));
    }
  };

  return (
    <div className="flex min-h-[calc(100vh-4rem)] items-center justify-center px-4 py-12">
      <div className="w-full max-w-md rounded-3xl border border-slate-200 bg-white p-8 shadow-xl dark:border-slate-800 dark:bg-slate-900">
        <h1 className="text-center text-2xl font-extrabold">Tạo tài khoản học viên</h1>
        <p className="mt-1 text-center text-sm text-slate-500">Bắt đầu học hàng chục khóa học chất lượng cao</p>

        <form onSubmit={handleSubmit(onSubmit)} className="mt-6 space-y-4">
          <div>
            <label className="mb-1.5 block text-xs font-bold text-slate-700 uppercase dark:text-slate-300">Họ và tên</label>
            <div className="relative">
              <User className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="text"
                {...register('fullName', { required: 'Vui lòng nhập họ tên' })}
                placeholder="Nguyễn Văn An"
                className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pr-4 pl-10 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
              />
            </div>
            {errors.fullName && <p className="mt-1 text-xs text-rose-600">{errors.fullName.message}</p>}
          </div>

          <div>
            <label className="mb-1.5 block text-xs font-bold text-slate-700 uppercase dark:text-slate-300">Email</label>
            <div className="relative">
              <Mail className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="email"
                {...register('email', { required: 'Vui lòng nhập email' })}
                placeholder="you@example.com"
                className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pr-4 pl-10 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
              />
            </div>
            {errors.email && <p className="mt-1 text-xs text-rose-600">{errors.email.message}</p>}
          </div>

          <div>
            <label className="mb-1.5 block text-xs font-bold text-slate-700 uppercase dark:text-slate-300">Mật khẩu</label>
            <div className="relative">
              <Lock className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="password"
                {...register('password', {
                  required: 'Vui lòng nhập mật khẩu',
                  minLength: { value: 6, message: 'Mật khẩu tối thiểu 6 ký tự' },
                })}
                placeholder="Ít nhất 6 ký tự"
                className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pr-4 pl-10 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
              />
            </div>
            {errors.password && <p className="mt-1 text-xs text-rose-600">{errors.password.message}</p>}
          </div>

          <div>
            <label className="mb-1.5 block text-xs font-bold text-slate-700 uppercase dark:text-slate-300">Xác nhận mật khẩu</label>
            <div className="relative">
              <Lock className="absolute top-1/2 left-3.5 h-4 w-4 -translate-y-1/2 text-slate-400" />
              <input
                type="password"
                {...register('confirmPassword', {
                  required: 'Vui lòng nhập lại mật khẩu',
                  validate: (v) => v === watch('password') || 'Mật khẩu xác nhận không khớp',
                })}
                placeholder="Nhập lại mật khẩu"
                className="w-full rounded-xl border border-slate-200 bg-slate-50 py-2.5 pr-4 pl-10 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
              />
            </div>
            {errors.confirmPassword && <p className="mt-1 text-xs text-rose-600">{errors.confirmPassword.message}</p>}
          </div>

          <button
            type="submit"
            disabled={isSubmitting}
            className="w-full rounded-xl bg-gradient-to-r from-blue-700 to-violet-600 py-3 text-sm font-bold text-white shadow-md hover:opacity-95 disabled:opacity-60"
          >
            {isSubmitting ? 'Đang tạo tài khoản...' : 'Đăng ký ngay'}
          </button>
        </form>

        <p className="mt-6 text-center text-sm text-slate-500">
          Đã có tài khoản?{' '}
          <Link to="/login" className="font-bold text-blue-700 hover:underline dark:text-blue-400">
            Đăng nhập
          </Link>
        </p>
      </div>
    </div>
  );
}

export function ForgotPasswordPage() {
  const toast = useToast();
  const navigate = useNavigate();
  const [step, setStep] = useState<'request' | 'reset'>('request');
  const [email, setEmail] = useState('');
  const [token, setToken] = useState('');
  const [newPassword, setNewPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [devTokenHint, setDevTokenHint] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  const handleRequest = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      const res = await api.post<{ message: string; devResetToken?: string }>('/auth/forgot-password', { email });
      toast.success(res.data.message);
      if (res.data.devResetToken) {
        setDevTokenHint(res.data.devResetToken);
        setToken(res.data.devResetToken);
      }
      setStep('reset');
    } catch (err) {
      toast.error(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  const handleReset = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    try {
      await api.post('/auth/reset-password', { email, token, newPassword, confirmPassword });
      toast.success('Đặt lại mật khẩu thành công! Vui lòng đăng nhập.');
      navigate('/login');
    } catch (err) {
      toast.error(getErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex min-h-[calc(100vh-4rem)] items-center justify-center px-4 py-12">
      <div className="w-full max-w-md rounded-3xl border border-slate-200 bg-white p-8 shadow-xl dark:border-slate-800 dark:bg-slate-900">
        <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl bg-blue-50 text-blue-700 dark:bg-blue-950 dark:text-blue-300">
          <KeyRound className="h-6 w-6" />
        </div>
        <h1 className="mt-4 text-center text-2xl font-extrabold">Khôi phục mật khẩu</h1>

        {step === 'request' ? (
          <form onSubmit={handleRequest} className="mt-6 space-y-4">
            <p className="text-center text-sm text-slate-500">Nhập email tài khoản của bạn để nhận mã đặt lại mật khẩu.</p>
            <input
              type="email"
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              placeholder="email@coursemanagement.vn"
              className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-2.5 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-950"
            />
            <button
              type="submit"
              disabled={loading}
              className="w-full rounded-xl bg-blue-700 py-3 text-sm font-bold text-white hover:bg-blue-800"
            >
              {loading ? 'Đang gửi...' : 'Gửi mã đặt lại'}
            </button>
          </form>
        ) : (
          <form onSubmit={handleReset} className="mt-6 space-y-4">
            {devTokenHint && (
              <div className="rounded-xl bg-amber-50 p-3 text-xs text-amber-800 dark:bg-amber-950/40 dark:text-amber-200">
                Mã xác thực môi trường Dev: <code className="font-bold">{devTokenHint}</code>
              </div>
            )}
            <input
              type="text"
              required
              value={token}
              onChange={(e) => setToken(e.target.value)}
              placeholder="Mã đặt lại mật khẩu"
              className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-2.5 text-sm dark:border-slate-800 dark:bg-slate-950"
            />
            <input
              type="password"
              required
              minLength={6}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
              placeholder="Mật khẩu mới (tối thiểu 6 ký tự)"
              className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-2.5 text-sm dark:border-slate-800 dark:bg-slate-950"
            />
            <input
              type="password"
              required
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              placeholder="Xác nhận mật khẩu mới"
              className="w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-2.5 text-sm dark:border-slate-800 dark:bg-slate-950"
            />
            <button
              type="submit"
              disabled={loading}
              className="w-full rounded-xl bg-blue-700 py-3 text-sm font-bold text-white hover:bg-blue-800"
            >
              {loading ? 'Đang cập nhật...' : 'Đặt lại mật khẩu'}
            </button>
          </form>
        )}
      </div>
    </div>
  );
}
