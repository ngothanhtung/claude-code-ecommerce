export default function AuthLayout({ children }: { children: React.ReactNode }) {
  return (
    <div className="container-page flex justify-center py-16">
      <div className="card w-full max-w-md p-8 sm:p-10">{children}</div>
    </div>
  );
}
