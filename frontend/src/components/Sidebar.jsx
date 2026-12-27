import { NavLink, useNavigate } from 'react-router-dom';
import logo from '../assets/haramaya-logo.png';
import { useAuth } from '../auth/AuthContext.jsx';
import { NAV } from '../navigation.js';
import Icon from './Icon.jsx';

const initials = (name) => name.split(' ').filter(Boolean).slice(0, 2).map((p) => p[0].toUpperCase()).join('');

export default function Sidebar() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const items = NAV[user.role] ?? [];

  const signOut = () => {
    logout();
    navigate('/login', { replace: true });
  };

  return (
    <nav className="side" aria-label="Main navigation">
      <div className="brand">
        <img src={logo} alt="Haramaya University logo" />
        <div>
          <b>OEMS</b>
          <small>Haramaya University</small>
        </div>
      </div>

      {items.map((item) => (
        <NavLink key={item.to} to={item.to} className={({ isActive }) => `nav-item${isActive ? ' on' : ''}`}>
          <Icon name={item.icon} />
          {item.label}
        </NavLink>
      ))}

      <div className="side-foot">
        <div className="avatar" aria-hidden="true">{initials(user.fullName)}</div>
        <div>
          <b>{user.fullName}</b>
          <small>{user.role}</small>
        </div>
        <button type="button" className="signout" onClick={signOut}>Sign out</button>
      </div>
    </nav>
  );
}
