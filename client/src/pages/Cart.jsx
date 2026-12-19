import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { CartIcon, CheckIcon, TrashIcon } from '../components/Icons.jsx';
import ProductPlaceholder from '../components/ProductPlaceholder.jsx';
import { api } from '../api.js';

function formatPrice(value) {
  return new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(value);
}

const emptyCheckout = {
  shippingAddressEn: '',
  shippingAddressAr: '',
  phone: '',
  note: '',
};

const inputClass = 'mt-2 w-full rounded-xl border border-slate-200 bg-slate-50 px-4 py-3 text-sm outline-none transition focus:border-brand-500 focus:bg-white focus:ring-2 focus:ring-brand-100';

export default function Cart() {
  const [cart, setCart] = useState(null);
  const [drafts, setDrafts] = useState({});
  const [checkout, setCheckout] = useState(emptyCheckout);
  const [order, setOrder] = useState(null);
  const [loading, setLoading] = useState(true);
  const [cartError, setCartError] = useState(null);
  const [checkoutError, setCheckoutError] = useState(null);
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const controller = new AbortController();

    api.get('/api/cart', { signal: controller.signal }).then(
      (result) => {
        setCart(result);
        setDrafts(Object.fromEntries(result.items.map((item) => [item.itemId, item.quantity])));
        setLoading(false);
      },
      (failure) => {
        if (failure.name !== 'AbortError') {
          setCartError(failure);
          setLoading(false);
        }
      },
    );

    return () => controller.abort();
  }, []);

  async function updateQuantity(itemId) {
    setBusy(true);
    setCartError(null);

    try {
      const result = await api.patch(`/api/cart/items/${itemId}`, { quantity: Number(drafts[itemId]) });
      setCart(result);
      setDrafts((current) => ({ ...current, [itemId]: result.items.find((item) => item.itemId === itemId).quantity }));
    } catch (failure) {
      setCartError(failure);
    } finally {
      setBusy(false);
    }
  }

  async function removeItem(itemId) {
    setBusy(true);
    setCartError(null);

    try {
      await api.delete(`/api/cart/items/${itemId}`);
      const result = await api.get('/api/cart');
      setCart(result);
      setDrafts(Object.fromEntries(result.items.map((item) => [item.itemId, item.quantity])));
    } catch (failure) {
      setCartError(failure);
    } finally {
      setBusy(false);
    }
  }

  function changeDraft(itemId, delta, currentQuantity) {
    const next = Math.min(50, Math.max(1, Number(drafts[itemId] ?? currentQuantity) + delta));
    setDrafts((draft) => ({ ...draft, [itemId]: next }));
  }

  async function submitCheckout(event) {
    event.preventDefault();
    setBusy(true);
    setCheckoutError(null);

    try {
      const result = await api.post('/api/orders', {
        ...checkout,
        paymentMethod: 'CashOnDelivery',
      });
      setOrder(result);
      const refreshed = await api.get('/api/cart');
      setCart(refreshed);
      setDrafts({});
    } catch (failure) {
      setCheckoutError(failure);
    } finally {
      setBusy(false);
    }
  }

  if (loading) {
    return <div className="h-96 animate-pulse rounded-3xl bg-white shadow-card" />;
  }

  if (cartError && !cart) {
    return <p className="rounded-2xl border border-red-200 bg-red-50 p-5 text-sm text-red-800" role="alert">{cartError.message}</p>;
  }

  return (
    <section className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <p className="text-xs font-semibold uppercase tracking-[0.3em] text-brand-600">Your basket</p>
          <h1 className="mt-2 text-3xl font-bold tracking-tight text-ink-950">Shopping cart</h1>
          <p className="mt-2 text-sm text-slate-500">Prices and totals are provided by the API.</p>
        </div>
        <Link className="text-sm font-semibold text-brand-600 hover:underline" to="/">← Continue shopping</Link>
      </div>

      {cartError && <p className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-800" role="alert">{cartError.message}</p>}

      {order && (
        <div className="flex flex-wrap items-center gap-3 rounded-2xl border border-emerald-200 bg-emerald-50 p-5 text-emerald-900">
          <span className="grid h-10 w-10 place-items-center rounded-full bg-emerald-600 text-white"><CheckIcon /></span>
          <div>
            <p className="font-semibold">Order placed</p>
            <p className="text-sm">Order {order.id} · Total {formatPrice(order.total)} · Cash on delivery</p>
          </div>
        </div>
      )}

      {cart?.items.length === 0 && (
        <div className="rounded-3xl border border-slate-200/80 bg-white p-12 text-center shadow-card">
          <span className="mx-auto grid h-14 w-14 place-items-center rounded-full bg-brand-50 text-brand-600"><CartIcon /></span>
          <p className="mt-4 text-lg font-semibold">Your cart is empty</p>
          <p className="mt-2 text-sm text-slate-500">Add something you like from the catalog.</p>
          <Link className="mt-6 inline-block rounded-xl bg-brand-500 px-6 py-3 font-semibold text-ink-950 transition hover:bg-brand-400" to="/">Browse products</Link>
        </div>
      )}

      {cart && cart.items.length > 0 && (
        <div className="grid gap-6 lg:grid-cols-[1.35fr_0.65fr] lg:items-start">
          <div className="space-y-4">
            {cart.items.map((item) => (
              <div className="flex flex-wrap items-center gap-4 rounded-2xl border border-slate-200/80 bg-white p-4 shadow-card sm:flex-nowrap" key={item.itemId}>
                <div className="w-24 shrink-0">
                  <ProductPlaceholder label="" name={item.productNameEn} />
                </div>
                <div className="min-w-40 flex-1">
                  <p className="font-semibold text-ink-950">{item.productNameEn}</p>
                  <p className="text-sm text-slate-500" lang="ar">{item.productNameAr}</p>
                  <p className="mt-1 text-sm text-brand-600">{formatPrice(item.unitPrice)} each</p>
                </div>
                <div className="flex items-center gap-2">
                  <button
                    aria-label={`Decrease quantity of ${item.productNameEn}`}
                    className="grid h-8 w-8 place-items-center rounded-full border border-slate-200 text-slate-600 hover:border-brand-500"
                    disabled={busy}
                    onClick={() => changeDraft(item.itemId, -1, item.quantity)}
                    type="button"
                  >
                    −
                  </button>
                  <input
                    aria-label={`Quantity of ${item.productNameEn}`}
                    className="w-14 rounded-lg border border-slate-200 bg-slate-50 py-2 text-center outline-none focus:border-brand-500"
                    max="50"
                    min="1"
                    onChange={(event) => setDrafts((current) => ({ ...current, [item.itemId]: event.target.value }))}
                    type="number"
                    value={drafts[item.itemId] ?? item.quantity}
                  />
                  <button
                    aria-label={`Increase quantity of ${item.productNameEn}`}
                    className="grid h-8 w-8 place-items-center rounded-full border border-slate-200 text-slate-600 hover:border-brand-500"
                    disabled={busy}
                    onClick={() => changeDraft(item.itemId, 1, item.quantity)}
                    type="button"
                  >
                    +
                  </button>
                </div>
                <button
                  className="rounded-lg border border-slate-200 px-3 py-2 text-sm font-medium text-ink-950 transition hover:border-brand-500 disabled:opacity-40"
                  disabled={busy}
                  onClick={() => updateQuantity(item.itemId)}
                  type="button"
                >
                  Update
                </button>
                <button
                  aria-label={`Remove ${item.productNameEn}`}
                  className="grid h-9 w-9 place-items-center rounded-lg text-slate-400 transition hover:bg-red-50 hover:text-red-600 disabled:opacity-40"
                  disabled={busy}
                  onClick={() => removeItem(item.itemId)}
                  type="button"
                >
                  <TrashIcon className="h-5 w-5" />
                </button>
                <p className="w-24 text-right font-bold text-ink-950">{formatPrice(item.lineTotal)}</p>
              </div>
            ))}
          </div>

          <aside className="space-y-4 lg:sticky lg:top-24">
            <div className="rounded-2xl bg-ink-950 p-6 text-white shadow-card">
              <p className="text-xs font-semibold uppercase tracking-[0.25em] text-brand-400">Order total</p>
              <p className="mt-2 text-3xl font-bold">{formatPrice(cart.total)}</p>
              <p className="mt-2 text-sm text-slate-400">{cart.items.length} item{cart.items.length === 1 ? '' : 's'} · Cash on delivery</p>
            </div>

            <form className="space-y-4 rounded-2xl border border-slate-200/80 bg-white p-6 shadow-card" onSubmit={submitCheckout}>
              <h2 className="text-lg font-semibold text-ink-950">Checkout</h2>
              <label className="block text-sm font-medium text-slate-600" htmlFor="addressEn">
                Address (English)
                <input
                  className={inputClass}
                  id="addressEn"
                  onChange={(event) => setCheckout((current) => ({ ...current, shippingAddressEn: event.target.value }))}
                  required
                  value={checkout.shippingAddressEn}
                />
              </label>
              <label className="block text-sm font-medium text-slate-600" htmlFor="addressAr">
                Address (Arabic)
                <input
                  className={inputClass}
                  id="addressAr"
                  lang="ar"
                  onChange={(event) => setCheckout((current) => ({ ...current, shippingAddressAr: event.target.value }))}
                  required
                  value={checkout.shippingAddressAr}
                />
              </label>
              <label className="block text-sm font-medium text-slate-600" htmlFor="phone">
                Phone
                <input
                  className={inputClass}
                  id="phone"
                  onChange={(event) => setCheckout((current) => ({ ...current, phone: event.target.value }))}
                  required
                  value={checkout.phone}
                />
              </label>
              <label className="block text-sm font-medium text-slate-600" htmlFor="note">
                Note (optional)
                <input
                  className={inputClass}
                  id="note"
                  onChange={(event) => setCheckout((current) => ({ ...current, note: event.target.value }))}
                  value={checkout.note}
                />
              </label>
              <button
                className="w-full rounded-xl bg-brand-500 px-6 py-3 font-semibold text-ink-950 shadow-lg shadow-brand-500/20 transition hover:bg-brand-400 disabled:opacity-50"
                disabled={busy}
                type="submit"
              >
                Place order
              </button>
              {checkoutError && <p className="rounded-xl border border-red-200 bg-red-50 p-3 text-sm text-red-800" role="alert">{checkoutError.message}</p>}
            </form>
          </aside>
        </div>
      )}
    </section>
  );
}
