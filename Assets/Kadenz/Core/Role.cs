namespace Kadenz.Core
{
    public enum Role
    {
        Engineer = 0,
        Pilot = 1,
    }

    public static class Roles
    {
        public const int Count = 2;
        public static readonly Role[] All = { Role.Engineer, Role.Pilot };
    }
}
