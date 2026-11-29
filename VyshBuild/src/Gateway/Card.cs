using System.Net;
using VyshBuild.Contracts;

namespace VyshBuild.Gateway;

public static class Card
{
    public static string Render(Report report)
    {
        var sub = report.Submission;
        var title = report.Success ? "Проверка пройдена" : "Проверка не пройдена";
        var color = report.Success ? "#126348" : "#a53124";
        var rows = string.Join("", report.Checks.Select(c =>
            $"<li><b>{(c.Passed ? "✓" : "×")} {WebUtility.HtmlEncode(c.Name)}</b> — {WebUtility.HtmlEncode(c.Detail)}</li>"));
        return $$"""
            <!doctype html><html lang="ru"><meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1"><title>ВышBuild · Отчёт</title>
            <style>body{background:#f3f4ee;color:#192b30;font:18px/1.5 system-ui;margin:0}
            main{max-width:40rem;margin:8vh auto;background:white;padding:clamp(1rem,5vw,3rem);
            border-top:6px solid {{color}};overflow-wrap:anywhere}h1{color:{{color}}}li{margin:.7rem 0}
            small{color:#4a5a60}a{color:#23568a}</style><main><small>ВышBuild / Отчёт проверки</small>
            <h1>{{title}}</h1><p><b>{{WebUtility.HtmlEncode(sub.Student)}}</b> · {{WebUtility.HtmlEncode(sub.Assignment)}}
            <br>{{WebUtility.HtmlEncode(sub.FileName)}}</p><h2>Ход проверки</h2><ul>{{rows}}</ul>
            <small>Проверено {{report.CheckedAt.UtcDateTime:yyyy-MM-dd HH:mm:ss}} UTC</small>
            <p><a href="/reports/{{sub.Id}}">Отчёт в JSON</a></p></main></html>
            """;
    }
}
