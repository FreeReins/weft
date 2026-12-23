<script>
  import { onMount } from 'svelte';
  import { api } from './lib/api.js';
  import { listen } from './lib/live.js';

  /** 'checking', 'ok' or 'down': whether the server answers /health. */
  let server = $state('checking');

  async function check() {
    try {
      const health = await api('GET', '/health');
      server = health?.status === 'ok' ? 'ok' : 'down';
    } catch {
      server = 'down';
    }
  }

  onMount(() => {
    check();
    return listen(() => check());
  });
</script>

<header class="topbar">
  <a class="brand" href="/">
    <img src="/icon.svg" alt="" width="24" height="24">
    <span>Weft</span>
  </a>
</header>

<main class="welcome">
  <h1>Your boards will live here</h1>
  <p>Weft is running. Sign-in comes next, then boards, lists and cards.</p>
  <p class="status" role="status">
    {#if server === 'checking'}Checking the server…{:else if server === 'ok'}The server is up.{:else}The server isn't answering. Check that Weft is running, then reload the page.{/if}
  </p>
</main>
