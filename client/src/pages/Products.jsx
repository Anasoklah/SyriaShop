import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ArrowIcon, SearchIcon } from '../components/Icons.jsx';
import ProductPlaceholder from '../components/ProductPlaceholder.jsx';
import { api } from '../api.js';

const PageSize = 12;

function formatPrice(value) {
  return new Intl.NumberFormat('en-US', { maximumFractionDigits: 2 }).format(value);
}

function SkeletonCard() {
  return (
    <div className="animate-pulse rounded-2xl border border-slate-200 bg-white p-3 shadow-card">
      <div className="aspect-[4/3] rounded-2xl bg-slate-200" />
      <div className="space-y-3 px-2 py-4">
        <div className="h-3 w-20 rounded bg-slate-200" />
        <div className="h-5 w-3/4 rounded bg-slate-200" />
        <div className="h-5 w-24 rounded bg-slate-200" />
      </div>
    </div>
  );
}

export default function Products() {
  const [params, setParams] = useSearchParams();
  const page = Number(params.get('page') || '1');
  const search = params.get('search') || '';
  const categoryId = params.get('categoryId') || '';
  const sortBy = params.get('sortBy') || 'Newest';
  const [searchText, setSearchText] = useState(search);
  const [categories, setCategories] = useState([]);
  const [categoryError, setCategoryError] = useState(null);
  const [products, setProducts] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);

  useEffect(() => {
    setSearchText(search);
  }, [search]);

  useEffect(() => {
    const controller = new AbortController();

    api.get('/api/categories?page=1&pageSize=100', { signal: controller.signal }).then(
      (result) => setCategories(result.items),
      (failure) => {
        if (failure.name !== 'AbortError') {
          setCategoryError(failure);
        }
      },
    );

    return () => controller.abort();
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    const query = new URLSearchParams({
      page: String(page),
      pageSize: String(PageSize),
      sortBy,
    });

    if (search) {
      query.set('search', search);
    }

    if (categoryId) {
      query.set('categoryId', categoryId);
    }

    setLoading(true);
    setError(null);

    api.get(`/api/products?${query}`, { signal: controller.signal }).then(
      (result) => {
        setProducts(result);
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
  }, [page, search, categoryId, sortBy]);

  function changeParam(key, value) {
    const next = new URLSearchParams(params);

    if (value) {
      next.set(key, value);
    } else {
      next.delete(key);
    }

    next.set('page', '1');
    setParams(next);
  }

  function goToPage(nextPage) {
    const next = new URLSearchParams(params);
    next.set('page', String(nextPage));
    setParams(next);
  }

  function submitSearch(event) {
    event.preventDefault();

    const next = new URLSearchParams(params);

    if (searchText.trim()) {
      next.set('search', searchText.trim());
    } else {
      next.delete('search');
    }

    next.set('page', '1');
    setParams(next);
  }

  return (
    <section className="space-y-8">
      <div className="relative overflow-hidden rounded-3xl bg-ink-950 px-6 py-10 text-white shadow-card sm:px-10 sm:py-14">
        <div className="absolute -right-24 -top-24 h-72 w-72 rounded-full bg-brand-500/20 blur-3xl" />
        <div className="absolute -bottom-32 left-1/3 h-64 w-64 rounded-full bg-brand-400/10 blur-3xl" />
        <div className="relative z-10 max-w-2xl">
          <p className="text-xs font-semibold uppercase tracking-[0.3em] text-brand-400">Welcome to SyriaShop</p>
          <h1 className="mt-3 text-3xl font-bold leading-tight tracking-tight sm:text-4xl">Everyday finds, picked with care.</h1>
          <p className="mt-3 text-slate-300">Browse real products from our catalog — simple, fast, and honest.</p>
          <form className="mt-7 flex flex-col gap-3 sm:flex-row" onSubmit={submitSearch}>
            <div className="relative flex-1">
              <SearchIcon className="pointer-events-none absolute left-4 top-1/2 h-5 w-5 -translate-y-1/2 text-slate-400" />
              <input
                aria-label="Search products"
                className="w-full rounded-xl border-0 bg-white py-3 pl-12 pr-4 text-ink-950 outline-none ring-brand-400 focus:ring-2"
                onChange={(event) => setSearchText(event.target.value)}
                placeholder="Search products"
                value={searchText}
              />
            </div>
            <button className="rounded-xl bg-brand-500 px-6 py-3 font-semibold text-ink-950 transition hover:bg-brand-400" type="submit">
              Search
            </button>
          </form>
        </div>
      </div>

      <div className="flex flex-wrap items-center gap-2">
        <button
          className={`rounded-full border px-4 py-2 text-sm font-medium transition ${categoryId ? 'border-slate-200 bg-white text-slate-600 hover:border-brand-400' : 'border-ink-950 bg-ink-950 text-white'}`}
          onClick={() => changeParam('categoryId', '')}
          type="button"
        >
          All products
        </button>
        {categories.map((category) => (
          <button
            className={`rounded-full border px-4 py-2 text-sm font-medium transition ${categoryId === category.id ? 'border-brand-500 bg-brand-500 text-ink-950' : 'border-slate-200 bg-white text-slate-600 hover:border-brand-400'}`}
            key={category.id}
            onClick={() => changeParam('categoryId', category.id)}
            type="button"
          >
            {category.nameEn}
          </button>
        ))}
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 className="text-xl font-semibold tracking-tight">The collection</h2>
          <p className="text-sm text-slate-500">
            {products ? `${products.totalCount} product${products.totalCount === 1 ? '' : 's'} available` : 'Curated from the live catalog'}
          </p>
        </div>
        <label className="flex items-center gap-3 text-sm text-slate-600" htmlFor="sortBy">
          Sort by
          <select
            className="rounded-xl border border-slate-200 bg-white px-4 py-2 text-ink-950 outline-none focus:border-brand-500"
            id="sortBy"
            onChange={(event) => changeParam('sortBy', event.target.value)}
            value={sortBy}
          >
            <option value="Newest">Newest</option>
            <option value="PriceAscending">Price: low to high</option>
            <option value="PriceDescending">Price: high to low</option>
            <option value="Name">Name</option>
          </select>
        </label>
      </div>

      {categoryError && <p className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-800" role="alert">{categoryError.message}</p>}
      {error && <p className="rounded-xl border border-red-200 bg-red-50 p-4 text-sm text-red-800" role="alert">{error.message}</p>}

      {loading && (
        <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
          {Array.from({ length: 6 }, (_, index) => <SkeletonCard key={index} />)}
        </div>
      )}

      {!loading && !error && products?.items.length === 0 && (
        <div className="rounded-2xl border border-slate-200 bg-white p-12 text-center shadow-card">
          <p className="text-lg font-semibold">Nothing here yet</p>
          <p className="mt-2 text-sm text-slate-500">Try a different search or category.</p>
        </div>
      )}

      {!loading && !error && products && products.items.length > 0 && (
        <>
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {products.items.map((product) => (
              <Link
                className="group overflow-hidden rounded-2xl border border-slate-200/80 bg-white shadow-card transition duration-300 hover:-translate-y-1 hover:border-brand-300 hover:shadow-xl"
                key={product.id}
                to={`/products/${encodeURIComponent(product.slug)}`}
              >
                <div className="p-3">
                  <ProductPlaceholder label={product.categorySlug} name={product.nameEn} />
                </div>
                <div className="px-5 pb-5 pt-1">
                  <h3 className="line-clamp-2 min-h-12 font-semibold leading-snug text-ink-950">{product.nameEn}</h3>
                  <div className="mt-4 flex items-end justify-between">
                    <div>
                      <p className="text-xs uppercase tracking-widest text-slate-400">Price</p>
                      <p className="text-lg font-bold text-ink-950">{formatPrice(product.price)}</p>
                    </div>
                    <span className="grid h-9 w-9 place-items-center rounded-full bg-brand-50 text-brand-600 transition group-hover:bg-brand-500 group-hover:text-ink-950">
                      <ArrowIcon className="h-4 w-4" />
                    </span>
                  </div>
                </div>
              </Link>
            ))}
          </div>

          <div className="flex items-center justify-center gap-4 pt-2 text-sm">
            <button
              className="rounded-full border border-slate-200 bg-white px-5 py-2 font-medium text-ink-950 transition hover:border-brand-500 disabled:opacity-40"
              disabled={!products.hasPrevious}
              onClick={() => goToPage(page - 1)}
              type="button"
            >
              Previous
            </button>
            <span className="text-slate-500">Page {products.page} of {products.totalPages}</span>
            <button
              className="rounded-full border border-slate-200 bg-white px-5 py-2 font-medium text-ink-950 transition hover:border-brand-500 disabled:opacity-40"
              disabled={!products.hasNext}
              onClick={() => goToPage(page + 1)}
              type="button"
            >
              Next
            </button>
          </div>
        </>
      )}
    </section>
  );
}
