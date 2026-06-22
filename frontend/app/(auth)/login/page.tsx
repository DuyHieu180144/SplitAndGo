import { Metadata } from "next";
import GoogleLoginButton from "./GoogleLoginButton";

export const metadata: Metadata = {
  title: "Đăng nhập — SplitAndGo",
};

const errorMessages: Record<string, string> = {
  google_denied: "Bạn đã huỷ đăng nhập bằng Google.",
  google_failed: "Đăng nhập bằng Google thất bại. Vui lòng thử lại.",
};

export default async function LoginPage({
  searchParams,
}: {
  searchParams: Promise<{ error?: string }>;
}) {
  const { error } = await searchParams;
  const errorMsg = error
    ? (errorMessages[error] ?? "Đã xảy ra lỗi. Vui lòng thử lại.")
    : null;

  return (
    <main className="min-h-screen bg-gradient-to-br from-blue-50 via-white to-indigo-50 flex items-center justify-center px-4 py-12">
      <div className="w-full max-w-md">

        {/* Card */}
        <div className="bg-white rounded-3xl shadow-xl px-8 py-10 sm:px-10">

          {/* Icon + branding */}
          <div className="flex flex-col items-center mb-8">
            <div className="w-16 h-16 rounded-2xl bg-blue-600 flex items-center justify-center shadow-md mb-4">
              {/* receipt / split icon */}
              <svg className="w-8 h-8 text-white" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round"
                  d="M9 7h6m0 10v-3m-3 3h.01M9 17h.01M9 11h.01M12 11h.01M15 11h.01M4 7h16a1 1 0 011 1v10a1 1 0 01-1 1H4a1 1 0 01-1-1V8a1 1 0 011-1z" />
              </svg>
            </div>
            <h1 className="text-2xl font-bold text-gray-900 tracking-tight">SplitAndGo</h1>
            <p className="mt-1 text-sm text-gray-500">Chia tiền nhóm, không còn rắc rối</p>
          </div>

          {/* Divider */}
          <div className="border-t border-gray-100 mb-8" />

          {/* Error */}
          {errorMsg && (
            <div className="flex items-start gap-3 mb-6 rounded-xl bg-red-50 border border-red-100 px-4 py-3">
              <svg className="w-5 h-5 text-red-500 mt-0.5 shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}>
                <path strokeLinecap="round" strokeLinejoin="round" d="M12 9v2m0 4h.01M10.29 3.86L1.82 18a2 2 0 001.71 3h16.94a2 2 0 001.71-3L13.71 3.86a2 2 0 00-3.42 0z" />
              </svg>
              <p className="text-sm text-red-700">{errorMsg}</p>
            </div>
          )}

          {/* CTA text */}
          <p className="text-center text-sm text-gray-600 mb-5">
            Đăng nhập để bắt đầu quản lý chi tiêu cùng bạn bè
          </p>

          {/* Google button */}
          <GoogleLoginButton />

          {/* Features hint */}
          <ul className="mt-8 space-y-2">
            {[
              "Tạo chuyến đi & ghi khoản chi",
              "Chia tiền tự động cho cả nhóm",
              "Gửi QR thanh toán đến từng người",
            ].map((text) => (
              <li key={text} className="flex items-center gap-2 text-xs text-gray-400">
                <svg className="w-4 h-4 text-blue-400 shrink-0" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2.5}>
                  <path strokeLinecap="round" strokeLinejoin="round" d="M5 13l4 4L19 7" />
                </svg>
                {text}
              </li>
            ))}
          </ul>
        </div>

        {/* Footer */}
        <p className="mt-6 text-center text-xs text-gray-400">
          Bằng cách đăng nhập, bạn đồng ý với{" "}
          <span className="underline cursor-pointer hover:text-gray-600 transition">điều khoản sử dụng</span>
          {" "}của chúng tôi.
        </p>
      </div>
    </main>
  );
}
