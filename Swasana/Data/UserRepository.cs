using System.Data;
using Swasana.Models;

namespace Swasana.Data;

public class UserRepository : BaseRepository<User>
{
    public UserRepository(DatabaseContext context) : base(context) { }

    protected override string TableName => "users";
    protected override string IdColumn => "user_id";

    // auth_id diisi otomatis oleh database (auth.uid()) dari token login, bukan dari aplikasi
    public override User Insert(User user) =>
        MapRows(Context.post("users", new { username = user.Username })).Single();

    // Profil milik pengguna yang sedang masuk. RLS hanya mengizinkan baris miliknya sendiri.
    public User? GetMilikSaya() => MapRows(Context.get("users?select=*")).FirstOrDefault();

    protected override User MapRow(DataRow row)
    {
        return new User
        {
            UserId = Convert.ToInt32(row["user_id"]),
            Username = Convert.ToString(row["username"]) ?? "",
            CreatedAt = Convert.ToDateTime(row["created_at"])
        };
    }
}
