import Icon from './Icon.jsx';

const KIND = {
  ok: { cls: 'a-ok', icon: 'check' },
  error: { cls: 'a-err', icon: 'alert' },
  warn: { cls: 'a-warn', icon: 'warn' },
  info: { cls: 'a-info', icon: 'info' },
};

/** Message box. kind: ok | error | warn | info. Errors are announced to screen readers. */
export default function Alert({ kind = 'info', title, children }) {
  const k = KIND[kind];
  return (
    <div className={`alert ${k.cls}`} role={kind === 'error' ? 'alert' : 'status'}>
      <Icon name={k.icon} />
      <div>
        {title && <b>{title}</b>}
        {children}
      </div>
    </div>
  );
}
