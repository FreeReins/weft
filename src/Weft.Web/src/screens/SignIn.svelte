<script>
  import FormError from '../components/FormError.svelte';
  import { signIn } from '../lib/session.svelte.js';
  import { pending } from '../lib/pending.js';

  let username = $state('');
  let password = $state('');
  let error = $state('');

  async function submit(event) {
    error = await pending(event, () => signIn(username, password));
  }
</script>

<main class="panel">
  <h1>Sign in to Weft</h1>
  <form onsubmit={submit}>
    <label>
      Username
      <input bind:value={username} name="username" autocomplete="username" required>
    </label>
    <label>
      Password
      <input bind:value={password} name="password" type="password" autocomplete="current-password" required>
    </label>
    <FormError message={error} />
    <button class="primary" type="submit">Sign in</button>
  </form>
</main>
