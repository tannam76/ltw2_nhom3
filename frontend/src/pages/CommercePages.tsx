import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ShoppingCart, Trash2 } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { useState } from 'react';
import { api, resolveFileUrl } from '../lib/api';
import { formatVnd, getErrorMessage } from '../lib/format';
import { useToast } from '../contexts/ToastContext';
import type { Cart, Order } from '../types';

export function CartPage() {
  const toast = useToast();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const [couponCode, setCouponCode] = useState('');

  const cartQuery = useQuery({
    queryKey: ['cart'],
    queryFn: async () => (await api.get<Cart>('/cart')).data,
  });

  const removeItem = useMutation({
    mutationFn: async (courseId: number) => (await api.delete<Cart>(`/cart/items/${courseId}`)).data,
    onSuccess: (cart) => {
      queryClient.setQueryData(['cart'], cart);
      toast.success('Đã xóa khóa học khỏi giỏ hàng.');
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  const applyCoupon = useMutation({
    mutationFn: async () => (await api.post<Cart>('/cart/apply-coupon', { code: couponCode })).data,
    onSuccess: (cart) => { queryClient.setQueryData(['cart'], cart); toast.success(cart.couponMessage || 'Đã áp dụng mã giảm giá.'); },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  const removeCoupon = useMutation({
    mutationFn: async () => (await api.delete<Cart>('/cart/coupon')).data,
    onSuccess: (cart) => { queryClient.setQueryData(['cart'], cart); setCouponCode(''); },
  });

  const checkout = useMutation({
    mutationFn: async () => {
      const order = (await api.post<Order>('/orders', { courseIds: cartQuery.data?.items.map((item) => item.courseId), couponCode: couponCode || undefined })).data;
      if (order.totalAmount === 0) return order;
      const intent = (await api.post<{ paymentId: number; orderCode: string; signature: string; paymentUrl: string }>('/payments/create', {
        orderId: order.id,
        provider: 'Sandbox',
        returnUrl: `${window.location.origin}/payment/result`,
      })).data;
      return { order, intent };
    },
    onSuccess: (result) => {
      if ('intent' in result) {
        toast.info('Đơn hàng đã tạo. Đang mở cổng thanh toán Sandbox.');
        window.location.assign(result.intent.paymentUrl);
      } else {
        toast.success('Thanh toán miễn phí hoàn tất!');
        void queryClient.invalidateQueries({ queryKey: ['cart', 'my-enrollments'] });
        navigate('/student/courses');
      }
    },
    onError: (err) => toast.error(getErrorMessage(err)),
  });

  if (cartQuery.isLoading) return <main className="mx-auto min-h-screen max-w-6xl px-4 py-10"><div className="h-64 animate-pulse rounded-2xl bg-slate-200" /></main>;
  const cart = cartQuery.data;
  if (!cart) return null;

  return (
    <main className="mx-auto min-h-screen max-w-6xl px-4 py-10">
      <Link to="/courses" className="text-sm font-semibold text-blue-700">← Tiếp tục mua sắm</Link>
      <h1 className="mt-4 flex items-center gap-3 text-2xl font-extrabold"><ShoppingCart className="h-7 w-7" />Giỏ hàng</h1>
      {cart.items.length === 0 ? (
        <div className="mt-6 rounded-2xl border border-slate-200 p-12 text-center dark:border-slate-800"><ShoppingCart className="mx-auto h-10 w-10 text-slate-400" /><p className="mt-3 text-slate-500">Giỏ hàng của bạn đang trống.</p><Link to="/courses" className="mt-5 inline-block rounded-xl bg-blue-700 px-5 py-2.5 text-sm font-bold text-white">Khám phá khóa học</Link></div>
      ) : (
        <div className="mt-6 grid gap-6 lg:grid-cols-12">
          <div className="space-y-3 lg:col-span-8">
            {cart.items.map((item) => (
              <article key={item.id} className="flex gap-4 rounded-2xl border border-slate-200 bg-white p-3 dark:border-slate-800 dark:bg-slate-900">
                <img src={resolveFileUrl(item.thumbnailUrl) || 'https://images.unsplash.com/photo-1516321318423-f06f85e504b3?auto=format&fit=crop&w=500&q=75'} alt="" className="h-24 w-36 rounded-xl object-cover" />
                <div className="min-w-0 flex-1 py-1">
                  <Link to={`/courses/${item.courseId}`} className="block truncate font-bold hover:text-blue-700">{item.title}</Link>
                  <p className="mt-1 text-xs text-slate-500">{item.instructorName}</p>
                  <div className="mt-3 flex items-center justify-between">
                    <div><span className="font-bold text-blue-700">{formatVnd(item.effectivePrice)}</span>{item.originalPrice > item.effectivePrice && <span className="ml-2 text-xs text-slate-400 line-through">{formatVnd(item.originalPrice)}</span>}</div>
                    <button onClick={() => removeItem.mutate(item.courseId)} className="rounded-lg p-2 text-rose-500 hover:bg-rose-50"><Trash2 className="h-4 w-4" /></button>
                  </div>
                </div>
              </article>
            ))}
          </div>
          <aside className="h-fit rounded-2xl border border-slate-200 bg-white p-5 lg:col-span-4 dark:border-slate-800 dark:bg-slate-900">
            <h2 className="font-bold">Tóm tắt đơn hàng</h2>
            <div className="mt-4 flex gap-2">
              <input value={couponCode} onChange={(e) => setCouponCode(e.target.value.toUpperCase())} placeholder="Mã giảm giá" className="min-w-0 flex-1 rounded-xl border px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-950" />
              <button onClick={() => applyCoupon.mutate()} disabled={!couponCode || applyCoupon.isPending} className="rounded-xl bg-slate-900 px-3 text-sm font-bold text-white disabled:opacity-50">Áp dụng</button>
            </div>
            {cart.couponCode && <button onClick={() => removeCoupon.mutate()} className="mt-2 text-xs font-semibold text-rose-600">Xóa mã {cart.couponCode}</button>}
            {cart.couponMessage && <p className="mt-2 text-xs text-slate-500">{cart.couponMessage}</p>}
            <dl className="mt-5 space-y-3 text-sm"><div className="flex justify-between"><dt className="text-slate-500">Tạm tính</dt><dd>{formatVnd(cart.subtotalAmount)}</dd></div><div className="flex justify-between"><dt className="text-slate-500">Giảm giá</dt><dd className="text-emerald-600">-{formatVnd(cart.discountAmount)}</dd></div><div className="flex justify-between border-t pt-3 text-base font-extrabold"><dt>Tổng cộng</dt><dd className="text-blue-700">{formatVnd(cart.totalAmount)}</dd></div></dl>
            <button onClick={() => checkout.mutate()} disabled={checkout.isPending} className="mt-5 w-full rounded-xl bg-gradient-to-r from-blue-700 to-violet-600 px-4 py-3 text-sm font-bold text-white disabled:opacity-60">{checkout.isPending ? 'Đang xử lý...' : 'Thanh toán'}</button>
          </aside>
        </div>
      )}
    </main>
  );
}
