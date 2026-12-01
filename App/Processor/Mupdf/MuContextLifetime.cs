using System;
using System.Collections.Generic;

namespace PDFPatcher.Processor {
    // MuPDFLib's first thread owns the shared native locks. Keep every context
    // alive until shutdown, then release worker clones before their owner.
    internal static class MuContextLifetime {
        static readonly MuPDF.Context Owner = MuPDF.Context.Instance;
        static readonly HashSet<MuPDF.Context> Contexts = new HashSet<MuPDF.Context> { Owner };
        static MuContextLifetime() {
            System.Windows.Forms.Application.ApplicationExit += (s, e) => Release();
            AppDomain.CurrentDomain.ProcessExit += (s, e) => Release();
        }
        internal static MuPDF.Context Current {
            get {
                var context = MuPDF.Context.Instance;
                lock (Contexts) Contexts.Add(context);
                return context;
            }
        }
        static void Release() {
            lock (Contexts) {
                if (Contexts.Count == 0) return;
                foreach (var context in Contexts) if (!Object.ReferenceEquals(context, Owner)) context.Dispose();
                Owner.Dispose();
                Contexts.Clear();
            }
        }
    }
}
