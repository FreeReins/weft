using Weft.Accounts.Engines;
using Weft.Accounts.Managers;
using Weft.Contracts;
using Weft.Contracts.Messages;

namespace Weft.Core.Tests.Accounts;

public class AccountTests
{
    private static readonly NewAccount Alex = new("Alex", "Alex P", "correct horse battery");

    private static SignInRequest SignIn(string username, string password) => new(username, password);

    private static (AccountManager Accounts, TestCore Core) Create()
    {
        var core = new TestCore();
        return (core.AccountManager(), core);
    }

    private static async Task<bool> Throws<TException>(Func<Task> action)
        where TException : Exception =>
        await Caught.From<TException>(action) is not null;

    private static KnownDevice Device(AccountSession account) => new(account.User.Id, account.Session.SessionVersion);

    private static async Task GuessAsync(AccountManager accounts, int times, KnownDevice? device = null)
    {
        for (var attempt = 0; attempt < times; attempt++)
        {
            await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", "wrong password"), device, default));
        }
    }

    [Test]
    public async Task The_first_account_is_an_admin_and_ends_setup()
    {
        var (accounts, core) = Create();

        await Assert.That((await accounts.DescribeSessionAsync(null, default)).SetupRequired).IsTrue();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        await Assert.That(admin.User.IsAdmin).IsTrue();
        await Assert.That(admin.Session.IsAdmin).IsTrue();
        await Assert.That(admin.User.Username).IsEqualTo("alex");
        await Assert.That(admin.User.DisplayName).IsEqualTo("Alex P");
        await Assert.That(core.Accounts.User("alex").PasswordHash.Contains(Alex.Password)).IsFalse();
        await Assert.That(core.Messages.Commits).IsEqualTo(1);
        await Assert.That((await accounts.DescribeSessionAsync(admin.User.Id, default)).SetupRequired).IsFalse();
    }

    [Test]
    public async Task Setup_gives_the_first_account_a_personal_workspace_it_owns()
    {
        var (accounts, _) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        var workspaces = await accounts.ListWorkspacesAsync(admin.User.Id, default);

        await Assert.That(workspaces.Count).IsEqualTo(1);
        await Assert.That(workspaces[0].Kind).IsEqualTo(WorkspaceKind.Personal);
        await Assert.That(workspaces[0].Role).IsEqualTo(WorkspaceRole.Owner);
        await Assert.That(workspaces[0].Name).IsEqualTo(AccountManager.PersonalWorkspaceName);
    }

    [Test]
    public async Task Workspaces_list_the_personal_one_first_then_teams_by_name()
    {
        var (accounts, core) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);
        foreach (var name in new[] { "zebra team", "Apple team" })
        {
            var team = new ResourceAccess.Contracts.Messages.Workspace { Name = name, Kind = WorkspaceKind.Team };
            core.Workspaces.Workspaces.Add(team);
            core.Workspaces.Members.Add(new() { WorkspaceId = team.Id, UserId = admin.User.Id, Role = WorkspaceRole.Member });
        }

        var names = (await accounts.ListWorkspacesAsync(admin.User.Id, default)).Select(workspace => workspace.Name).ToList();

        await Assert.That(string.Join(",", names)).IsEqualTo($"{AccountManager.PersonalWorkspaceName},Apple team,zebra team");
    }

    [Test]
    public async Task Setup_can_only_be_done_once()
    {
        var (accounts, _) = Create();
        await accounts.CreateFirstAdminAsync(Alex, default);

        await Assert.That(await Throws<ConflictException>(() =>
            accounts.CreateFirstAdminAsync(new NewAccount("sam", "Sam", "another long password"), default))).IsTrue();
    }

    [Test]
    [Arguments("ab", "long enough password")]
    [Arguments("has space", "long enough password")]
    [Arguments("sam", "short")]
    public async Task Weak_passwords_and_bad_usernames_are_refused(string username, string password)
    {
        var (accounts, _) = Create();

        await Assert.That(await Throws<RuleViolationException>(() =>
            accounts.CreateFirstAdminAsync(new NewAccount(username, string.Empty, password), default))).IsTrue();
    }

    [Test]
    public async Task Signing_in_needs_the_right_password_and_ignores_the_usernames_case()
    {
        var (accounts, _) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        await Assert.That((await accounts.SignInAsync(SignIn(" ALEX ", Alex.Password), null, default)).User.Id).IsEqualTo(admin.User.Id);
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", "wrong password"), null, default))).IsTrue();
    }

    [Test]
    public async Task Too_many_wrong_passwords_lock_the_account_for_a_while()
    {
        var (accounts, core) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        await GuessAsync(accounts, SecurityEngine.MaxFailedSignIns);

        // Locked: even the right password is refused.
        await Assert.That(core.Accounts.User("alex").LockedUntil).IsEqualTo(core.Clock.Now.AddMinutes(SecurityEngine.LockoutMinutes));
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", Alex.Password), null, default))).IsTrue();

        core.Clock.Now += TimeSpan.FromMinutes(SecurityEngine.LockoutMinutes + 1);
        await Assert.That((await accounts.SignInAsync(SignIn("alex", Alex.Password), null, default)).User.Id).IsEqualTo(admin.User.Id);
        await Assert.That(core.Accounts.User("alex").FailedSignIns).IsEqualTo(0);
    }

    [Test]
    public async Task A_refused_sign_in_doesnt_say_whether_the_account_exists_or_is_locked()
    {
        var (accounts, _) = Create();
        await accounts.CreateFirstAdminAsync(Alex, default);

        var unknown = await Caught.From<NotSignedInException>(() => accounts.SignInAsync(SignIn("nobody", "wrong password"), null, default));
        var wrong = await Caught.From<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", "wrong password"), null, default));
        await GuessAsync(accounts, SecurityEngine.MaxFailedSignIns);
        var locked = await Caught.From<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", Alex.Password), null, default));

        await Assert.That(unknown!.Message).Contains($"{SecurityEngine.LockoutMinutes} minutes");
        await Assert.That(string.Join("|", new[] { wrong, locked }.Select(error => error!.Message).Distinct())).IsEqualTo(unknown.Message);
    }

    [Test]
    public async Task A_device_that_signed_in_before_isnt_locked_out_by_someone_guessing()
    {
        var (accounts, core) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        // A stranger locks the account from their own device.
        await GuessAsync(accounts, SecurityEngine.MaxFailedSignIns);
        await Assert.That(core.Accounts.User("alex").LockedUntil > core.Clock.Now).IsTrue();

        // The owner's own device still gets in, and its typo doesn't count towards a lock.
        var owners = Device(admin);
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", "typo"), owners, default))).IsTrue();
        await Assert.That((await accounts.SignInAsync(SignIn("alex", Alex.Password), owners, default)).User.Id).IsEqualTo(admin.User.Id);

        // A cookie from someone else's account doesn't help, and new devices stay locked out.
        var strangers = new KnownDevice(Guid.CreateVersion7(), admin.Session.SessionVersion);
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", Alex.Password), strangers, default))).IsTrue();
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", Alex.Password), null, default))).IsTrue();
    }

    [Test]
    public async Task A_password_change_stops_older_devices_skipping_the_lockout()
    {
        var (accounts, core) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);
        var before = Device(admin);
        var changed = await accounts.ChangePasswordAsync(admin.User.Id, new ChangePasswordRequest(Alex.Password, "a brand new password"), default);

        // Someone who signed in before the change is a stranger now: their guesses count, and lock them out.
        await GuessAsync(accounts, SecurityEngine.MaxFailedSignIns, before);
        await Assert.That(core.Accounts.User("alex").LockedUntil > core.Clock.Now).IsTrue();
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", "a brand new password"), before, default))).IsTrue();

        // The device that made the change is still known.
        await Assert.That((await accounts.SignInAsync(SignIn("alex", "a brand new password"), Device(changed), default)).User.Id).IsEqualTo(admin.User.Id);
    }

    [Test]
    public async Task Setup_waits_for_another_setup_to_finish_and_then_finds_it_done()
    {
        var (accounts, core) = Create();

        // Another setup is between its check and its commit.
        var other = await core.SetupLock.TakeAsync(default);
        var waiting = accounts.CreateFirstAdminAsync(Alex, default);
        await Assert.That(waiting.IsCompleted).IsFalse();

        // It made the first account; this one then finds Weft already set up.
        core.Accounts.Users.Add(new() { Username = "sam", IsAdmin = true });
        other.Dispose();
        await Assert.That(await Throws<ConflictException>(() => waiting)).IsTrue();
        await Assert.That(core.Accounts.Users.Count).IsEqualTo(1);
    }

    [Test]
    public async Task Sign_ins_sent_at_once_cant_check_more_passwords_than_the_limit()
    {
        var (accounts, core) = Create();
        await accounts.CreateFirstAdminAsync(Alex, default);

        // Other attempts have been counted up to the limit and are still having their passwords checked.
        core.Accounts.User("alex").FailedSignIns = SecurityEngine.MaxFailedSignIns;

        // The next isn't checked, so even the right password is refused.
        await Assert.That(await Throws<NotSignedInException>(() => accounts.SignInAsync(SignIn("alex", Alex.Password), null, default))).IsTrue();
        await Assert.That(core.Accounts.User("alex").FailedSignIns).IsEqualTo(SecurityEngine.MaxFailedSignIns + 1);
    }

    [Test]
    public async Task A_successful_sign_in_clears_earlier_mistakes()
    {
        var (accounts, core) = Create();
        await accounts.CreateFirstAdminAsync(Alex, default);

        await GuessAsync(accounts, SecurityEngine.MaxFailedSignIns - 1);
        await accounts.SignInAsync(SignIn("alex", Alex.Password), null, default);

        await Assert.That(core.Accounts.User("alex").FailedSignIns).IsEqualTo(0);
        await Assert.That(core.Accounts.User("alex").LockedUntil is null).IsTrue();
    }

    [Test]
    public async Task Changing_your_own_password_needs_the_current_one_and_ends_other_sessions()
    {
        var (accounts, _) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        await Assert.That(await Throws<RuleViolationException>(() =>
            accounts.ChangePasswordAsync(admin.User.Id, new ChangePasswordRequest("not it", "a brand new password"), default))).IsTrue();
        var changed = await accounts.ChangePasswordAsync(admin.User.Id, new ChangePasswordRequest(Alex.Password, "a brand new password"), default);

        await Assert.That(changed.Session.SessionVersion).IsGreaterThan(admin.Session.SessionVersion);
        await Assert.That((await accounts.SignInAsync(SignIn("alex", "a brand new password"), null, default)).User.Id).IsEqualTo(admin.User.Id);
    }

    [Test]
    public async Task Signing_out_everywhere_ends_every_older_session()
    {
        var (accounts, _) = Create();
        var admin = await accounts.CreateFirstAdminAsync(Alex, default);

        var fresh = await accounts.SignOutEverywhereAsync(admin.User.Id, default);

        await Assert.That(fresh.Session.SessionVersion).IsGreaterThan(admin.Session.SessionVersion);
        await Assert.That((await accounts.FindSessionAsync(admin.User.Id, default))!.SessionVersion).IsEqualTo(fresh.Session.SessionVersion);
    }
}
