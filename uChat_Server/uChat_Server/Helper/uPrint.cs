namespace uChat_Server.Helper {
    public enum PType {
        Info,
        Warning,
        Error
    }

    public static class uPrint {
        public static void WriteLine(PType type, params string[] context) {
            var prefix = type == PType.Info ? "Info" : 
                         type == PType.Warning ? "Warning" : "Error";

            var sentence = string.Join(' ', context).TrimEnd(".");

            Console.Write($"[{prefix}] {sentence}.\n");
        }

        public static void End() {
            Console.WriteLine("Press any key to end program...");
            Console.ReadKey(true);
        }
    }
}
