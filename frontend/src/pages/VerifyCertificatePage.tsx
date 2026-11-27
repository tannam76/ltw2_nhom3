import React, { useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { Award, CheckCircle2, Search, XCircle } from 'lucide-react';
import { api } from '../lib/api';
import { formatDate, getErrorMessage } from '../lib/format';

interface VerifyResult {
  valid: boolean;
  certificateCode: string;
  studentName: string;
  courseTitle: string;
  instructorName: string;
  issuedAt: string;
  isRevoked: boolean;
  revokedReason?: string;
}

export function VerifyCertificatePage() {
  const { code: routeCode } = useParams<{ code?: string }>();
  const [code, setCode] = useState(routeCode || '');
  const [result, setResult] = useState<VerifyResult | null>(null);
  const [errorMsg, setErrorMsg] = useState('');
  const [loading, setLoading] = useState(false);

  const verifyCode = async (target: string) => {
    if (!target.trim()) return;
    setLoading(true);
    setErrorMsg('');
    setResult(null);
    try {
      const res = await api.get<VerifyResult>(`/certificates/verify/${encodeURIComponent(target.trim())}`);
      setResult(res.data);
    } catch (err) {
      setErrorMsg(getErrorMessage(err, 'Không tìm thấy chứng chỉ hợp lệ.'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    if (routeCode) {
      setCode(routeCode);
      void verifyCode(routeCode);
    }
  }, [routeCode]);

  const onSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    void verifyCode(code);
  };

  return (
    <div className="mx-auto max-w-3xl px-4 py-14 sm:px-6">
      <div className="text-center">
        <div className="mx-auto flex h-14 w-14 items-center justify-center rounded-2xl bg-gradient-to-br from-blue-700 to-violet-600 text-white shadow-lg">
          <Award className="h-7 w-7" />
        </div>
        <h1 className="mt-4 text-3xl font-extrabold">Xác minh chứng chỉ trực tuyến</h1>
        <p className="mt-2 text-sm text-slate-500">
          Nhập mã chứng chỉ (ví dụ: <code>CERT-2026-0010007</code>) để kiểm tra tính hợp lệ công khai.
        </p>
      </div>

      <form onSubmit={onSubmit} className="mt-8 flex gap-3">
        <div className="relative flex-1">
          <Search className="absolute top-1/2 left-4 h-4 w-4 -translate-y-1/2 text-slate-400" />
          <input
            type="text"
            value={code}
            onChange={(e) => setCode(e.target.value)}
            placeholder="Nhập mã xác minh chứng chỉ..."
            className="w-full rounded-xl border border-slate-200 bg-white py-3 pr-4 pl-11 text-sm outline-none focus:border-blue-600 dark:border-slate-800 dark:bg-slate-900"
          />
        </div>
        <button
          type="submit"
          disabled={loading}
          className="rounded-xl bg-blue-700 px-6 py-3 text-sm font-bold text-white hover:bg-blue-800"
        >
          {loading ? 'Đang kiểm tra...' : 'Xác minh'}
        </button>
      </form>

      {errorMsg && (
        <div className="mt-8 flex items-center gap-3 rounded-2xl border border-rose-200 bg-rose-50 p-5 text-rose-800 dark:border-rose-900 dark:bg-rose-950/30 dark:text-rose-200">
          <XCircle className="h-6 w-6 shrink-0" />
          <div>
            <div className="font-bold">Chứng chỉ không hợp lệ</div>
            <div className="text-sm">{errorMsg}</div>
          </div>
        </div>
      )}

      {result && (
        <div
          className={`mt-8 rounded-3xl border p-8 shadow-lg ${
            result.valid
              ? 'border-emerald-200 bg-white dark:border-emerald-900 dark:bg-slate-900'
              : 'border-rose-200 bg-rose-50 dark:border-rose-900 dark:bg-rose-950/30'
          }`}
        >
          <div className="flex items-center gap-3">
            {result.valid ? (
              <CheckCircle2 className="h-8 w-8 text-emerald-600" />
            ) : (
              <XCircle className="h-8 w-8 text-rose-600" />
            )}
            <div>
              <span className={`text-xs font-bold uppercase ${result.valid ? 'text-emerald-600' : 'text-rose-600'}`}>
                {result.valid ? 'Chứng chỉ hợp lệ & Đã xác thực' : 'Chứng chỉ đã bị thu hồi'}
              </span>
              <h2 className="text-xl font-extrabold">{result.certificateCode}</h2>
            </div>
          </div>

          <dl className="mt-6 grid grid-cols-1 gap-4 border-t border-slate-100 pt-6 text-sm sm:grid-cols-2 dark:border-slate-800">
            <div>
              <dt className="text-slate-500">Học viên được cấp</dt>
              <dd className="mt-1 font-bold">{result.studentName}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Khóa học</dt>
              <dd className="mt-1 font-bold">{result.courseTitle}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Giảng viên phụ trách</dt>
              <dd className="mt-1 font-semibold">{result.instructorName}</dd>
            </div>
            <div>
              <dt className="text-slate-500">Ngày cấp</dt>
              <dd className="mt-1 font-semibold">{formatDate(result.issuedAt)}</dd>
            </div>
          </dl>
        </div>
      )}
    </div>
  );
}
