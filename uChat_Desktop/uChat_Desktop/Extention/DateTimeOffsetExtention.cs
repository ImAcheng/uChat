namespace uChat_Desktop.Extention {
    internal static class DateTimeOffsetExtention {
        public static string ToFormat(this DateTimeOffset self) {
            return self.ToString("yyyy-MM-dd HH:mm");
        }
    }
}
