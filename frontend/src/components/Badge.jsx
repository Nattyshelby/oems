const COLOR = { green: 'b-green', gold: 'b-gold', red: 'b-red', blue: 'b-blue', grey: 'b-grey' };

export default function Badge({ color = 'grey', children }) {
  return <span className={`badge ${COLOR[color]}`}>{children}</span>;
}

export const roleColor = (role) => ({ Student: 'blue', Instructor: 'gold', Administrator: 'green' }[role] ?? 'grey');
