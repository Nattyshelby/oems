/** Eyebrow + title + subtitle used at the top of every page (matches the Figma design). */
export default function PageHeader({ eyebrow, title, subtitle, children }) {
  return (
    <div className="pagehead">
      <div>
        {eyebrow && <span className="eyebrow">{eyebrow}</span>}
        <h1 className="title">{title}</h1>
        {subtitle && <p className="sub">{subtitle}</p>}
      </div>
      {children}
    </div>
  );
}
