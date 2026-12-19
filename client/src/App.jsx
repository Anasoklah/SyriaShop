import { BrowserRouter, Link, Navigate, NavLink, Route, Routes, useLocation, useNavigate } from 'react-router-dom';
import { CartIcon } from './components/Icons.jsx';
import { AuthProvider, useAuth } from './AuthContext.jsx';
import Cart from './pages/Cart.jsx';
import Login from './pages/Login.jsx';
import ProductDetail from './pages/ProductDetail.jsx';
import Products from './pages/Products.jsx';
import Register from './pages/Register.jsx';

function Logo() {
  return (
    <Link className="flex items-center gap-3" to="/">
      <span className="grid h-9 w-9 place-items-center rounded-xl bg-brand-500 text-lg font-black text-ink-950 shadow-lg shadow-brand-500/20">S</span>
      <span className="text-lg font-semibold tracking-tight text-white">Syria<span className="text-brand-400">Shop</span></span>
    </Link>
  );
}

function RequireAuth({ children }) {
  const { authenticated, ready } = useAuth();
  const location = useLocation();

  if (!ready) {
    return <p className="py-20 text-center text-slate-600">Restoring session…</p>;
  }

  if (!authenticated) {
    return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  }

  return children;
}

function Header() {
  const { authenticated, logout } = useAuth();
  const navigate = useNavigate();

  async function handleLogout() {
    await logout();
    navigate('/');
  }

  const linkClass = ({ isActive }) =>
    `rounded-full px-4 py-2 transition ${isActive ? 'bg-white/10 text-brand-300' : 'text-slate-300 hover:bg-white/5 hover:text-white'}`;

  return (
    <header className="sticky top-0 z-30 border-b border-white/10 bg-ink-950/95 backdrop-blur">
      <div className="mx-auto flex max-w-6xl items-center justify-between gap-4 px-4 py-4">
        <Logo />
        <nav className="flex items-center gap-1 text-sm font-medium">
          <NavLink className={linkClass} end to="/">Products</NavLink>
          <NavLink className={linkClass} to="/cart">
            <span className="inline-flex items-center gap-2"><CartIcon className="h-4 w-4" /> Cart</span>
          </NavLink>
          {authenticated ? (
            <button
              className="ml-2 rounded-full border border-white/20 px-4 py-2 text-white transition hover:border-brand-400 hover:text-brand-300"
              onClick={handleLogout}
              type="button"
            >
              Logout
            </button>
          ) : (
            <>
              <NavLink className={linkClass} to="/login">Login</NavLink>
              <NavLink
                className="ml-2 rounded-full bg-brand-500 px-4 py-2 font-semibold text-ink-950 transition hover:bg-brand-400"
                to="/register"
              >
                Register
              </NavLink>
            </>
          )}
        </nav>
      </div>
    </header>
  );
}

function Footer() {
  return (
    <footer className="border-t border-slate-200 bg-white/70">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-2 px-4 py-6 text-sm text-slate-500">
        <span>SyriaShop — a small shop, done properly.</span>
        <span>Catalog · Cart · Cash on delivery</span>
      </div>
    </footer>
  );
}

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <div className="flex min-h-screen flex-col">
          <Header />
          <main className="mx-auto w-full max-w-6xl flex-1 px-4 pb-16 pt-8">
            <Routes>
              <Route path="/" element={<Products />} />
              <Route path="/products/:slug" element={<ProductDetail />} />
              <Route path="/login" element={<Login />} />
              <Route path="/register" element={<Register />} />
              <Route path="/cart" element={<RequireAuth><Cart /></RequireAuth>} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
          </main>
          <Footer />
        </div>
      </AuthProvider>
    </BrowserRouter>
  );
}
