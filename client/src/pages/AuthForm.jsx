import { useState } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { ArrowIcon, CheckIcon } from '../components/Icons.jsx';
import { useAuth } from '../AuthContext.jsx';

export default function AuthForm({ mode }) {
  const { login, register } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState(null);
  const [submitting, setSubmitting] = useState(false);

  const isLogin = mode === 'login';

  async function submit(event) {
    event.preventDefault();
    setSubmitting(true);
    setError(null);

    try {
      if (isLogin) {
        await login(email, password);
      } else {
        await register(email, password);
      }

      navigate(location.state?.from || '/', { replace: true });
    } catch (failure) {
      setError(failure);
    } finally {
      setSubmitting(false);
    }
  }

  const inputClass = 'mt-2 w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-3 outline-none transition focus:border-brand-500 focus:bg-white focus:ring-2 focus:ring-brand-100';

  return (
    <section className="mx-auto max-w-5xl">
      <div className="grid overflow-hidden rounded-3xl border border-slate-200/80 bg-white shadow-card md:grid-cols-2">
        <div className="relative hidden overflow-hidden bg-ink-950 p-10 text-white md:flex md:flex-col md:justify-between">
          <div className="absolute -right-20 -top-20 h-72 w-72 rounded-full bg-brand-500/20 blur-3xl" />
          <div className="relative z-10 flex items-center gap-3">
            <span className="grid h-9 w-9 place-items-center rounded-xl bg-brand-500 font-black text-ink-950">S</span>
            <span className="font-semibold tracking-tight">Syria<span className="text-brand-400">Shop</span></span>
          </div>
          <div className="relative z-10">
            <h2 className="text-3xl font-bold tracking-tight">{isLogin ? 'Welcome back.' : 'Join the shop.'}</h2>
            <p className="mt-3 max-w-sm text-slate-300">
              {isLogin ? 'Sign in to manage your cart and orders.' : 'Create an account to start shopping in minutes.'}
            </p>
            <div className="mt-8 space-y-3 text-sm text-slate-300">
              <p className="flex items-center gap-3"><CheckIcon className="h-5 w-5 text-brand-400" /> Real catalog, real prices</p>
              <p className="flex items-center gap-3"><CheckIcon className="h-5 w-5 text-brand-400" /> Cash on delivery</p>
              <p className="flex items-center gap-3"><CheckIcon className="h-5 w-5 text-brand-400" /> Fast, simple checkout</p>
            </div>
          </div>
          <p className="relative z-10 text-xs text-slate-500">Catalog · Cart · Orders</p>
        </div>

        <div className="p-8 sm:p-10">
          <h1 className="text-2xl font-bold tracking-tight text-ink-950">{isLogin ? 'Login' : 'Create account'}</h1>
          <p className="mt-2 text-sm text-slate-500">
            {isLogin ? 'Enter your details to continue.' : 'Register and you are ready to shop.'}
          </p>

          <form className="mt-8 space-y-5" onSubmit={submit}>
            <label className="block text-sm font-medium text-slate-700" htmlFor="email">
              Email address
              <input
                autoComplete="email"
                className={inputClass}
                id="email"
                onChange={(event) => setEmail(event.target.value)}
                placeholder="you@example.com"
                required
                type="email"
                value={email}
              />
            </label>
            <label className="block text-sm font-medium text-slate-700" htmlFor="password">
              Password
              <input
                autoComplete={isLogin ? 'current-password' : 'new-password'}
                className={inputClass}
                id="password"
                onChange={(event) => setPassword(event.target.value)}
                placeholder="••••••••"
                required
                type="password"
                value={password}
              />
            </label>
            <button
              className="flex w-full items-center justify-center gap-2 rounded-xl bg-brand-500 px-6 py-3 font-semibold text-ink-950 shadow-lg shadow-brand-500/20 transition hover:bg-brand-400 disabled:opacity-50"
              disabled={submitting}
              type="submit"
            >
              {isLogin ? 'Login' : 'Create account'}
              {!submitting && <ArrowIcon className="h-5 w-5" />}
            </button>
          </form>

          {error && <p className="mt-5 rounded-xl border border-red-200 bg-red-50 p-3 text-sm text-red-800" role="alert">{error.message}</p>}

          <p className="mt-8 text-center text-sm text-slate-500">
            {isLogin ? (
              <>New here? <Link className="font-semibold text-brand-600 hover:underline" to="/register">Create an account</Link></>
            ) : (
              <>Already have an account? <Link className="font-semibold text-brand-600 hover:underline" to="/login">Login</Link></>
            )}
          </p>
        </div>
      </div>
    </section>
  );
}
