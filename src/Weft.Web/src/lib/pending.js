// Runs a form's work once: a second submit while the first is still going does nothing.
// Returns the error message to show, or '' when it worked.
export async function pending(event, work) {
  event.preventDefault();
  const form = event.currentTarget;
  if (form.dataset.busy) return '';
  form.dataset.busy = '1';
  try {
    await work();
    return '';
  } catch (error) {
    return error.message;
  } finally {
    delete form.dataset.busy;
  }
}
