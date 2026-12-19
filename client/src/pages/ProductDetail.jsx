import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowIcon, CartIcon, CheckIcon } from '../components/Icons.jsx';
import ProductPlaceholder from '../components/ProductPlaceholder.jsx';
import { api } from '../api.js';
import { useAuth } from '../AuthContext.jsx';

function formatPrice(value) {
  return new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(value);
}

export default function ProductDetail() {
  const { slug } = useParams();
  const navigate = useNavigate();
  const { authenticated } = useAuth();
  const [product, setProduct] = useState(null);
  const [quantity, setQuantity] = useState(1);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const [adding, setAdding] = useState(false);

  useEffect(() => {
    const controller = new AbortController();

    setLoading(true);
    setError(null);

    api.get(`/api/products/${encodeURIComponent(slug)}`, { signal: controller.signal }).then(
      (result) => {
        setProduct(result);
        setLoading(false);
      },
      (failure) => {
        if (failure.name !== 'AbortError') {
          setError(failure);
          setLoading(false);
        }
      },
    );

    return () => controller.abort();
  }, [slug]);

  async function addToCart() {
    if (!authenticated) {
      navigate('/login', { state: { from: `/products/${slug}` } });
      return;
    }

    setAdding(true);
    setError(null);

    try {
      await api.post('/api/cart', { productId: product.id, quantity });
      navigate('/cart');
    } catch (failure) {
      setError(failure);
    } finally {
      setAdding(false);
    }
  }

  if (loading) {
    return <div className="h-96 animate-pulse rounded-3xl bg-white shadow-card" />;
  }

  if (error) {
    return <p className="rounded-2xl border border-red-200 bg-red-50 p-5 text-sm text-red-800" role="alert">{error.message}</p>;
  }

  if (!product) {
    return <p className="text-slate-500">Product not found.</p>;
  }

  return (
    <section className="space-y-6">
      <nav aria-label="Breadcrumb" className="flex flex-wrap items-center gap-2 text-sm text-slate-500">
        <Link className="hover:text-brand-600" to="/">Products</Link>
        <span>/</span>
        <span>{product.categoryNameEn}</span>
        <span>/</span>
        <span className="text-ink-950">{product.nameEn}</span>
      </nav>

      <div className="grid gap-6 lg:grid-cols-[1.1fr_0.9fr]">
        <div className="rounded-3xl border border-slate-200/80 bg-white p-4 shadow-card">
          <ProductPlaceholder label={product.categoryNameEn} large name={product.nameEn} />
        </div>

        <div className="flex flex-col gap-5 rounded-3xl border border-slate-200/80 bg-white p-6 shadow-card sm:p-8">
          <div className="flex flex-wrap items-center gap-2">
            <span className="rounded-full bg-brand-50 px-3 py-1 text-xs font-semibold uppercase tracking-wider text-brand-600">{product.categoryNameEn}</span>
            <span className={`rounded-full px-3 py-1 text-xs font-semibold ${product.stock > 0 ? 'bg-emerald-50 text-emerald-700' : 'bg-slate-100 text-slate-600'}`}>
              {product.stock > 0 ? `${product.stock} in stock` : 'Out of stock'}
            </span>
          </div>

          <div>
            <h1 className="text-3xl font-bold tracking-tight text-ink-950">{product.nameEn}</h1>
            <p className="mt-2 text-lg text-slate-600" lang="ar">{product.nameAr}</p>
          </div>

          <p className="text-3xl font-bold text-ink-950">{formatPrice(product.price)}</p>

          {product.descriptionEn && <p className="leading-relaxed text-slate-600">{product.descriptionEn}</p>}
          {product.descriptionAr && (
            <p className="rounded-xl border-r-4 border-brand-500 bg-brand-50/60 px-4 py-3 leading-relaxed text-slate-700" lang="ar">
              {product.descriptionAr}
            </p>
          )}

          <div className="mt-auto space-y-4 border-t border-slate-100 pt-5">
            <div className="flex items-center justify-between">
              <span className="text-sm font-medium text-slate-600">Quantity</span>
              <div className="flex items-center gap-3">
                <button
                  aria-label="Decrease quantity"
                  className="grid h-9 w-9 place-items-center rounded-full border border-slate-200 text-lg text-slate-600 transition hover:border-brand-500 hover:text-brand-600 disabled:opacity-40"
                  disabled={quantity <= 1}
                  onClick={() => setQuantity((current) => Math.max(1, current - 1))}
                  type="button"
                >
                  −
                </button>
                <span className="w-8 text-center text-lg font-semibold">{quantity}</span>
                <button
                  aria-label="Increase quantity"
                  className="grid h-9 w-9 place-items-center rounded-full border border-slate-200 text-lg text-slate-600 transition hover:border-brand-500 hover:text-brand-600 disabled:opacity-40"
                  disabled={quantity >= 50}
                  onClick={() => setQuantity((current) => Math.min(50, current + 1))}
                  type="button"
                >
                  +
                </button>
              </div>
            </div>
            <button
              className="flex w-full items-center justify-center gap-2 rounded-xl bg-brand-500 px-6 py-4 font-semibold text-ink-950 shadow-lg shadow-brand-500/20 transition hover:bg-brand-400 disabled:opacity-50"
              disabled={adding || product.stock === 0}
              onClick={addToCart}
              type="button"
            >
              {adding ? 'Adding…' : authenticated ? 'Add to cart' : 'Sign in to add to cart'}
              {adding ? null : authenticated ? <CartIcon className="h-5 w-5" /> : <ArrowIcon className="h-5 w-5" />}
            </button>
            {!authenticated && <p className="text-center text-xs text-slate-500">You will be redirected to login first.</p>}
            {error && <p className="text-sm text-red-700" role="alert">{error.message}</p>}
            <p className="flex items-center justify-center gap-2 text-xs text-slate-500">
              <CheckIcon className="h-4 w-4 text-emerald-600" /> Cash on delivery available
            </p>
          </div>
        </div>
      </div>
    </section>
  );
}
