import { Link } from 'react-router-dom';

export default function NotFoundPage() {
  return (
    <div className="center-screen">
      <div className="card" style={{ maxWidth: 480, width: '100%', margin: 24, textAlign: 'center' }}>
        <span className="eyebrow">Error 404</span>
        <h1 className="title">Page not found</h1>
        <p className="sub" style={{ marginBottom: 16 }}>The page you are looking for does not exist.</p>
        <Link className="btn primary" to="/">Go to the start page</Link>
      </div>
    </div>
  );
}
