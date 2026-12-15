using WPPTEST.Configuration;
using WPPTEST.Scheduling;

namespace WPPTEST.Tests;

public class WorkScheduleTests
{
    // 2026-09-18 é sexta, 19 sábado, 20 domingo, 21 segunda.
    private static readonly WorkSchedule Schedule = new(new ScheduleOptions
    {
        Windows =
        {
            [DayOfWeek.Monday] = new WorkWindow { StartHour = 9, EndHour = 20 },
            [DayOfWeek.Tuesday] = new WorkWindow { StartHour = 9, EndHour = 20 },
            [DayOfWeek.Wednesday] = new WorkWindow { StartHour = 9, EndHour = 20 },
            [DayOfWeek.Thursday] = new WorkWindow { StartHour = 9, EndHour = 20 },
            [DayOfWeek.Friday] = new WorkWindow { StartHour = 9, EndHour = 20 },
            [DayOfWeek.Saturday] = new WorkWindow { StartHour = 10, EndHour = 13 },
        }
    });

    [Theory]
    [InlineData("2026-09-18 09:00", true)]
    [InlineData("2026-09-18 20:30", true)]
    [InlineData("2026-09-18 21:00", false)]
    [InlineData("2026-09-18 08:59", false)]
    [InlineData("2026-09-19 09:59", false)]
    [InlineData("2026-09-19 10:00", true)]
    [InlineData("2026-09-19 13:30", true)]
    [InlineData("2026-09-19 14:00", false)]
    [InlineData("2026-09-20 12:00", false)]
    public void IsOpen_respeita_a_janela_de_cada_dia(string moment, bool expected)
    {
        Assert.Equal(expected, Schedule.IsOpen(DateTime.Parse(moment)));
    }

    [Theory]
    [InlineData("2026-09-18 15:20", "2026-09-18 16:00")]
    [InlineData("2026-09-18 20:10", "2026-09-19 10:00")]
    [InlineData("2026-09-19 12:30", "2026-09-19 13:00")]
    [InlineData("2026-09-19 13:05", "2026-09-21 09:00")]
    [InlineData("2026-09-20 11:00", "2026-09-21 09:00")]
    [InlineData("2026-09-21 06:30", "2026-09-21 09:00")]
    [InlineData("2026-09-21 23:30", "2026-09-22 09:00")]
    public void NextRun_cai_sempre_numa_hora_cheia_dentro_do_expediente(string reference, string expected)
    {
        Assert.Equal(DateTime.Parse(expected), Schedule.NextRun(DateTime.Parse(reference)));
    }

    [Fact]
    public void NextRun_sem_nenhuma_janela_falha()
    {
        var empty = new WorkSchedule(new ScheduleOptions());

        Assert.Throws<InvalidOperationException>(() => empty.NextRun(DateTime.Parse("2026-09-18 10:00")));
    }
}
