<script>
  /** The message to show, or '' for none. */
  let { message } = $props();
</script>

<p class="form-error" role="alert">{message}</p>

<style>
  .form-error {
    min-height: 1.45em;
    margin: 0;
    color: var(--bad);
  }
</style>
