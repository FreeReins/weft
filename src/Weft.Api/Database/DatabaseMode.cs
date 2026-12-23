namespace Weft.Api.Database;

/// <summary>Where Weft's PostgreSQL database comes from (the Database:Mode setting).</summary>
public enum DatabaseMode
{
    /// <summary>Weft runs its own PostgreSQL, from the copy shipped with it, keeping the data under Data:Root.</summary>
    Bundled,

    /// <summary>Weft connects to a PostgreSQL server someone else runs, given by ConnectionStrings:Weft.</summary>
    External,
}
