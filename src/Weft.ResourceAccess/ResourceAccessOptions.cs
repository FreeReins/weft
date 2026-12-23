namespace Weft.ResourceAccess;

/// <summary>Where the resource accessors find Weft's database and files, resolved from settings by Weft.Core.</summary>
/// <param name="ConnectionString">The PostgreSQL connection string (ConnectionStrings:Weft).</param>
/// <param name="BackupFolder">The folder backups are written to and read from (Data:Backups).</param>
public sealed record ResourceAccessOptions(string ConnectionString, string BackupFolder);
