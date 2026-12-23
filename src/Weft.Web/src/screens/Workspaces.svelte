<script>
  import { onMount } from 'svelte';
  import { api } from '../lib/api.js';
  import { session } from '../lib/session.svelte.js';

  /** The signed-in person's workspaces (WorkspaceResponse), or null while loading. */
  let workspaces = $state(null);
  let error = $state('');

  onMount(async () => {
    try {
      workspaces = await api('GET', '/api/workspaces');
    } catch (failure) {
      // The session ended elsewhere (signed out everywhere, or the password changed): ask to sign in again.
      if (failure.status === 401) {
        session.user = null;
        session.screen = 'sign-in';
        return;
      }
      error = failure.message;
    }
  });

  const roles = { Owner: 'Owner', Admin: 'Admin', Member: 'Member', Viewer: 'Viewer' };
</script>

<main class="page">
  <h1>Your workspaces</h1>
  {#if error}
    <p role="alert">{error}</p>
  {:else if workspaces === null}
    <p class="muted">Loading your workspaces…</p>
  {:else}
    <ul class="workspaces">
      {#each workspaces as workspace (workspace.id)}
        <li class="workspace">
          <h2>{workspace.name}</h2>
          <p class="muted">{workspace.kind === 'Personal' ? 'Just you' : 'Team'} · {roles[workspace.role]}</p>
          <p class="empty">No boards yet. Boards come next.</p>
        </li>
      {/each}
    </ul>
  {/if}
</main>

<style>
  .workspaces {
    list-style: none;
    padding: 0;
    display: grid;
    gap: var(--space-4);
    grid-template-columns: repeat(auto-fill, minmax(16rem, 1fr));
  }

  .workspace {
    background: var(--surface);
    border: 1px solid var(--border);
    border-radius: var(--radius);
    padding: var(--space-4);
    box-shadow: var(--shadow);
  }

  h2 { font-size: 17px; margin: 0; }

  .workspace p { margin: var(--space-1) 0 0; }

  .empty { color: var(--text-muted); margin-top: var(--space-3) !important; }
</style>
