import Alert from './Alert.jsx';
import PageHeader from './PageHeader.jsx';

/** Temporary page body. Each workstream replaces its placeholder with the real screen. */
export default function Placeholder({ eyebrow, title, stories, owner }) {
  return (
    <>
      <PageHeader eyebrow={eyebrow} title={title} />
      <Alert kind="info" title="This screen is not built yet">
        User stories: {stories}. Owner: {owner}. Replace this component with the real screen.
      </Alert>
    </>
  );
}
