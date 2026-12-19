const palettes = [
  ['from-amber-100', 'to-orange-200', 'text-amber-900'],
  ['from-teal-100', 'to-emerald-200', 'text-emerald-900'],
  ['from-indigo-100', 'to-violet-200', 'text-indigo-900'],
  ['from-rose-100', 'to-pink-200', 'text-rose-900'],
  ['from-sky-100', 'to-cyan-200', 'text-cyan-900'],
];

function initials(name) {
  return name
    .split(/\s+/)
    .slice(0, 2)
    .map((word) => word[0]?.toUpperCase() ?? '')
    .join('');
}

export default function ProductPlaceholder({ name, label, large = false }) {
  const index = [...name].reduce((sum, character) => sum + character.charCodeAt(0), 0) % palettes.length;
  const [from, to, tone] = palettes[index];

  return (
    <div className={`relative isolate flex items-center justify-center overflow-hidden rounded-2xl bg-gradient-to-br ${from} ${to} ${large ? 'min-h-80' : 'aspect-[4/3]'}`}>
      <div className="absolute -right-10 -top-12 h-40 w-40 rounded-full border-[20px] border-white/40" />
      <div className="absolute -bottom-16 -left-10 h-44 w-44 rounded-full bg-white/30" />
      <div className={`relative z-10 px-6 text-center ${tone}`}>
        <div className={`font-bold tracking-tight ${large ? 'text-6xl' : 'text-4xl'}`}>{initials(name)}</div>
        {label && <p className="mt-2 text-xs font-semibold uppercase tracking-[0.2em] opacity-70">{label}</p>}
      </div>
    </div>
  );
}
