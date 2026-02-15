using System;

namespace InfoTrack.Utilities
{
    // KISS: Single place to define "now" semantics.
    // Rule: Backend persists and computes timestamps in UTC.
    public static class SystemClock
    {
        public static DateTime UtcNow => DateTime.UtcNow;

        // Start of current UTC day.
        public static DateTime UtcTodayDate => DateTime.UtcNow.Date;
    }
}

