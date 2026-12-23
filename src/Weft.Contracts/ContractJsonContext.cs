using System.Text.Json;
using System.Text.Json.Serialization;
using Weft.Contracts.Messages;

namespace Weft.Contracts;

/// <summary>
/// The JSON shapes of every request, response, command and event in <c>Weft.Contracts.Messages</c>, made by the
/// source generator at build time instead of by reflection while running. The API reads and writes request and
/// response bodies with it, and the message bus stores commands and events with it. Records used inside the listed
/// ones, and their enums, are included automatically; add a line here for each new request, response, command or
/// event that is used on its own. Enums are written by name.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
// Accounts
[JsonSerializable(typeof(SessionResponse))]
[JsonSerializable(typeof(NewAccount))]
[JsonSerializable(typeof(SignInRequest))]
[JsonSerializable(typeof(UserResponse))]
[JsonSerializable(typeof(ChangePasswordRequest))]
[JsonSerializable(typeof(IReadOnlyList<WorkspaceResponse>))]
public sealed partial class ContractJsonContext : JsonSerializerContext;
