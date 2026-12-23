<script>
  import FormError from '../components/FormError.svelte';
  import { createFirstAccount } from '../lib/session.svelte.js';
  import { pending } from '../lib/pending.js';

  let username = $state('');
  let displayName = $state('');
  let password = $state('');
  let error = $state('');

  async function submit(event) {
    error = await pending(event, () => createFirstAccount(username, displayName, password));
  }
</script>

<main class="panel">
  <h1>Welcome to Weft</h1>
  <p class="muted">Make the first account. It runs this Weft, and gets a personal workspace for your own boards.</p>
  <form onsubmit={submit}>
    <div class="field">
      <label for="setup-username">Username</label>
      <input id="setup-username" aria-describedby="setup-username-hint" bind:value={username} name="username" autocomplete="username" required minlength="3" maxlength="32">
      <span class="hint" id="setup-username-hint">3 to 32 letters, numbers, dots, dashes or underscores.</span>
    </div>
    <div class="field">
      <label for="setup-display-name">Display name</label>
      <input id="setup-display-name" aria-describedby="setup-display-name-hint" bind:value={displayName} name="displayName" autocomplete="name" maxlength="100">
      <span class="hint" id="setup-display-name-hint">Shown to people you share boards with. Leave it blank to use your username.</span>
    </div>
    <div class="field">
      <label for="setup-password">Password</label>
      <input id="setup-password" aria-describedby="setup-password-hint" bind:value={password} name="password" type="password" autocomplete="new-password" required minlength="8">
      <span class="hint" id="setup-password-hint">At least 8 characters.</span>
    </div>
    <FormError message={error} />
    <button class="primary" type="submit">Create account</button>
  </form>
</main>
