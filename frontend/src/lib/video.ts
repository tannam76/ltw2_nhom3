export function getYouTubeEmbedUrl(url?: string | null, autoplay = false): string | null {
  if (!url) return null;

  try {
    const parsed = new URL(url);
    const host = parsed.hostname.toLowerCase().replace(/^www\./, '');
    let videoId: string | undefined;

    if (host === 'youtu.be') {
      videoId = parsed.pathname.split('/').filter(Boolean)[0];
    } else if (host === 'youtube.com' || host === 'm.youtube.com' || host === 'youtube-nocookie.com') {
      videoId = parsed.searchParams.get('v') ?? undefined;
      if (!videoId) {
        const segments = parsed.pathname.split('/').filter(Boolean);
        if (['embed', 'shorts', 'live', 'v'].includes(segments[0] ?? '')) {
          videoId = segments[1];
        }
      }
    } else {
      return null;
    }

    if (!videoId || !/^[A-Za-z0-9_-]{11}$/.test(videoId)) return null;
    const query = new URLSearchParams({ rel: '0' });
    if (autoplay) query.set('autoplay', '1');
    return `https://www.youtube-nocookie.com/embed/${videoId}?${query.toString()}`;
  } catch {
    return null;
  }
}
