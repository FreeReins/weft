// Listens to /api/live, which names the part of Weft that changed (Weft.Api/Live/LiveTopics.cs). The page then loads
// that part again through the normal API. After a reconnect every topic is sent to the handler as 'reconnected',
// since topics sent while the page was away are not repeated.
export function listen(onTopic) {
  const source = new EventSource('/api/live');
  let opened = false;
  source.addEventListener('open', () => {
    if (opened) onTopic('reconnected');
    opened = true;
  });
  // Named events: each topic arrives as its own event type.
  const topics = ['version'];
  for (const topic of topics) source.addEventListener(topic, () => onTopic(topic));
  return () => source.close();
}
