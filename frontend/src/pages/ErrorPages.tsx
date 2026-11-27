import { Link } from 'react-router-dom';
import { AlertOctagon, Home, ShieldAlert } from 'lucide-react';

export function ForbiddenPage() {
  return (
    <div className="flex min-h-[70vh] flex-col items-center justify-center px-4 text-center">
      <ShieldAlert className="h-16 w-16 text-amber-500" />
      <h1 className="mt-4 text-5xl font-extrabold text-slate-900 dark:text-white">403</h1>
      <p className="mt-2 text-lg font-semibold">Bạn không có quyền truy cập trang này</p>
      <p className="mt-1 max-w-md text-sm text-slate-500">Tài khoản của bạn không thuộc nhóm quyền được phép thực hiện thao tác này.</p>
      <Link to="/" className="mt-6 inline-flex items-center gap-2 rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">
        <Home className="h-4 w-4" /> Về trang chủ
      </Link>
    </div>
  );
}

export function NotFoundPage() {
  return (
    <div className="flex min-h-[70vh] flex-col items-center justify-center px-4 text-center">
      <AlertOctagon className="h-16 w-16 text-blue-600" />
      <h1 className="mt-4 text-5xl font-extrabold text-slate-900 dark:text-white">404</h1>
      <p className="mt-2 text-lg font-semibold">Không tìm thấy trang yêu cầu</p>
      <p className="mt-1 max-w-md text-sm text-slate-500">Đường dẫn bạn truy cập không tồn tại hoặc đã bị di chuyển.</p>
      <Link to="/" className="mt-6 inline-flex items-center gap-2 rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">
        <Home className="h-4 w-4" /> Về trang chủ
      </Link>
    </div>
  );
}

export function ServerErrorPage() {
  return (
    <div className="flex min-h-[70vh] flex-col items-center justify-center px-4 text-center">
      <AlertOctagon className="h-16 w-16 text-rose-600" />
      <h1 className="mt-4 text-5xl font-extrabold text-slate-900 dark:text-white">500</h1>
      <p className="mt-2 text-lg font-semibold">Đã xảy ra lỗi hệ thống</p>
      <p className="mt-1 max-w-md text-sm text-slate-500">Máy chủ đang gặp sự cố tạm thời. Vui lòng thử lại sau ít phút.</p>
      <Link to="/" className="mt-6 inline-flex items-center gap-2 rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">
        <Home className="h-4 w-4" /> Về trang chủ
      </Link>
    </div>
  );
}
