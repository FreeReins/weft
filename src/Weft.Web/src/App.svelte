<script>
  import { onMount } from 'svelte';
  import { session, loadSession, signOut } from './lib/session.svelte.js';
  import { listen } from './lib/live.js';
  import Setup from './screens/Setup.svelte';
  import SignIn from './screens/SignIn.svelte';
  import Workspaces from './screens/Workspaces.svelte';

  /** Why signing out didn't work, shown next to the button. */
  let signOutError = $state('');

  onMount(() => {
    loadSession();
  });

  async function leave() {
    try {
      await signOut();
      signOutError = '';
    } catch (error) {
      signOutError = `${error.message} You're still signed in; try again.`;
    }
  }

  // The live stream needs a signed-in user, so it only runs while someone is.
  $effect(() => {
    if (session.screen !== 'ready') return;
    return listen(() => {});
  });
</script>

<header class="topbar">
  <a class="brand" href="/">
    <img src="/icon.svg" alt="" width="24" height="24">
    <span>Weft</span>
  </a>
  {#if session.user}
    <span class="spacer"></span>
    <span class="muted">{session.user.displayName}</span>
    {#if signOutError}<span class="bad" role="alert">{signOutError}</span>{/if}
    <button type="button" onclick={leave}>Sign out</button>
  {/if}
</header>

{#if session.error}
  <main class="panel">
    <h1>Weft can't be reached</h1>
    <p role="alert">{session.error} Check that Weft is running, then reload the page.</p>
  </main>
{:else if session.screen === 'setup'}
  <Setup />
{:else if session.screen === 'sign-in'}
  <SignIn />
{:else if session.screen === 'ready'}
  <Workspaces />
{/if}
