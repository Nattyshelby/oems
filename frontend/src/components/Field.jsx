/** Label + control + error message, wired together for screen readers. */
export default function Field({ id, label, error, hint, children, wide }) {
  return (
    <div className="field" style={wide ? { gridColumn: '1 / -1' } : undefined}>
      <label htmlFor={id}>{label}</label>
      {children}
      {hint && !error && <span className="hint">{hint}</span>}
      {error && <span id={`${id}-error`} className="errtxt">{error}</span>}
    </div>
  );
}
