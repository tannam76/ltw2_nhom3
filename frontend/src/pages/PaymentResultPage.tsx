import { useEffect, useRef, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { CheckCircle2, XCircle } from 'lucide-react';
import { api } from '../lib/api';
import { getErrorMessage } from '../lib/format';

export function PaymentResultPage() {
  const [params] = useSearchParams();
  const started = useRef(false);
  const [status, setStatus] = useState<'processing' | 'success' | 'failed'>('processing');
  const [message, setMessage] = useState('Đang xác nhận thanh toán Sandbox...');

  useEffect(() => {
    if (started.current) return;
    started.current = true;

    const orderCode = params.get('orderCode');
    const transactionCode = params.get('tx');
    if (!orderCode || !transactionCode) {
      setStatus('failed');
      setMessage('Thiếu thông tin đơn hàng hoặc mã giao dịch.');
      return;
    }

    void api.post('/payments/sandbox/confirm', {
      orderCode,
      transactionCode,
      succeed: true,
      idempotencyKey: `${orderCode}:${transactionCode}:Succeeded`,
    }).then(() => {
      setStatus('success');
      setMessage('Thanh toán đã được xác nhận. Khóa học đã được kích hoạt.');
    }).catch((error) => {
      setStatus('failed');
      setMessage(getErrorMessage(error));
    });
  }, [params]);

  return (
    <main className="mx-auto min-h-[60vh] max-w-xl px-4 py-16 text-center">
      {status === 'processing' && (
        <div className="mx-auto h-12 w-12 animate-spin rounded-full border-4 border-blue-100 border-t-blue-700" />
      )}
      {status === 'success' && <CheckCircle2 className="mx-auto h-16 w-16 text-emerald-500" />}
      {status === 'failed' && <XCircle className="mx-auto h-16 w-16 text-rose-500" />}
      <h1 className="mt-5 text-2xl font-extrabold">
        {status === 'success' ? 'Thanh toán thành công' : status === 'failed' ? 'Xác nhận thất bại' : 'Đang xử lý'}
      </h1>
      <p className="mt-3 text-sm text-slate-500 dark:text-slate-400">{message}</p>
      <div className="mt-6 flex justify-center gap-3">
        <Link to="/student/courses" className="rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">
          Khóa học của tôi
        </Link>
        <Link to="/cart" className="rounded-xl border px-5 py-2.5 text-sm font-bold">
          Quay lại giỏ hàng
        </Link>
      </div>
    </main>
  );
}
