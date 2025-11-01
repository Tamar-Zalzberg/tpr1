
using System.CommandLine;
using System.Reflection.Metadata;
var rootCommand = new RootCommand();

var bundleOption = new Option<string>("--output", "File path and name");
bundleOption.AddAlias("-o");
var languageOption = new Option<string>("--language", "File path and name");
languageOption.AddAlias("-l");
var noteOption = new Option<bool>("--note", "File path and name");
noteOption.AddAlias("-n");
var sortOption = new Option<string>("--sort", "File path and name");
sortOption.AddAlias("-s");
var removeOption = new Option<bool>("--remove-empty-lines", "File path and name");
removeOption.AddAlias("-r");
var authorOption = new Option<string>("--author", "File path and name");
authorOption.AddAlias("-a");

var bundleCommand = new Command("bundle", "אורזת קבצי קוד לקובץ אחד");
bundleCommand.AddOption(bundleOption);
bundleCommand.AddOption(languageOption);
bundleCommand.AddOption(noteOption);
bundleCommand.AddOption(sortOption);
bundleCommand.AddOption(removeOption);
bundleCommand.AddOption(authorOption);


bundleCommand.SetHandler((output, language, note, sort, remove, author) =>
{
    //  בדיקה שהמשתמש ציין שפה (חובה)
    if (string.IsNullOrWhiteSpace(language))
    {
        Console.WriteLine("❌ חובה לציין שפה או all.");
        return;
    }

    // יצירת נתיב לקובץ ה-bundle
    output = Path.IsPathRooted(output) ? output : Path.Combine(Directory.GetCurrentDirectory(), output);

    //  כתיבת שם היוצר בראש הקובץ אם נבחר
    if (!string.IsNullOrWhiteSpace(author))
        File.WriteAllText(output, $"// Author: {author}{Environment.NewLine}{Environment.NewLine}");
    else
        File.WriteAllText(output, ""); // אם אין author, מתחילים בקובץ ריק

    //  בחירת קבצים לפי שפה
    var allFiles = Directory.GetFiles(Directory.GetCurrentDirectory());
    var selectedFiles = language.ToLower() == "all"
        ? allFiles.ToArray()
        : allFiles.Where(f => language.Split(',').Any(ext => f.EndsWith($".{ext.Trim()}", StringComparison.OrdinalIgnoreCase))).ToArray();
    //  מיון הקבצים לפי sort
    selectedFiles = sort?.ToLower() switch
    {
        "type" => selectedFiles.OrderBy(f => Path.GetExtension(f)).ToArray(),
        _ => selectedFiles.OrderBy(f => Path.GetFileName(f)).ToArray()
    };
    // עבור על כל קובץ והוסף לתוך ה-bundle
    foreach (var file in selectedFiles)
    {
        if (note)
            File.AppendAllText(output, $"// Source: {Path.GetRelativePath(Directory.GetCurrentDirectory(), file)}{Environment.NewLine}");

        var content = File.ReadAllText(file);
        if (remove)
            content = string.Join(Environment.NewLine, content.Split(Environment.NewLine).Where(line => !string.IsNullOrWhiteSpace(line)));
        File.AppendAllText(output, content + Environment.NewLine);
    }

    Console.WriteLine($"✅ הקובץ נוצר בהצלחה: {output}");

}, bundleOption, languageOption, noteOption, sortOption, removeOption, authorOption);

var createRspCommand = new Command("create-rsp", "יצירת קובץ תגובה עם פקודה מוכנה");

createRspCommand.SetHandler(() =>
{
    Console.WriteLine("=== יצירת קובץ תגובה (response file) ===\n");

    // 1. Output
    string output;
    do
    {
        Console.Write("הכנס שם קובץ פלט (למשל: MyBundle.dll): ");
        output = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(output))
            Console.WriteLine("❌ שם קובץ לא יכול להיות ריק.");
    } while (string.IsNullOrWhiteSpace(output));

    // 2. Language
    string language;
    do
    {
        Console.Write("בחר שפה (C#, F# או all): ");
        language = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(language) ||
            !new[] { "C#", "F#", "all" }.Contains(language, StringComparer.OrdinalIgnoreCase))
            Console.WriteLine("❌ הזן C#, F# או all בלבד.");
    } while (string.IsNullOrWhiteSpace(language) ||
             !new[] { "C#", "F#", "all" }.Contains(language, StringComparer.OrdinalIgnoreCase));

    // 3. Note
    bool note = false;
    string noteInput;
    do
    {
        Console.Write("להוסיף הערת מקור בקובץ? (כן/לא): ");
        noteInput = Console.ReadLine()?.Trim().ToLower();
        if (noteInput == "כן") note = true;
        else if (noteInput == "לא") note = false;
        else Console.WriteLine("❌ הזן 'כן' או 'לא'.");
    } while (noteInput != "כן" && noteInput != "לא");

    // 4. Sort
    string sort;
    do
    {
        Console.Write("בחר מיון קבצים (name/type): ");
        sort = Console.ReadLine()?.Trim().ToLower();
        if (sort != "name" && sort != "type")
            Console.WriteLine("❌ הזן 'name' או 'type'.");
    } while (sort != "name" && sort != "type");

    // 5. Remove empty lines
    bool removeEmpty = false;
    string removeInput;
    do
    {
        Console.Write("להסיר שורות ריקות? (כן/לא): ");
        removeInput = Console.ReadLine()?.Trim().ToLower();
        if (removeInput == "כן") removeEmpty = true;
        else if (removeInput == "לא") removeEmpty = false;
        else Console.WriteLine("❌ הזן 'כן' או 'לא'.");
    } while (removeInput != "כן" && removeInput != "לא");

    // 6. Author
    Console.Write("שם היוצר (אפשר להשאיר ריק): ");
    string author = Console.ReadLine()?.Trim();

    // בניית הפקודה המלאה
    string command = $"dotnet bundle --output {output} --language {language} --note {note} --sort {sort} --remove-empty-lines {removeEmpty}";
    if (!string.IsNullOrWhiteSpace(author))
        command += $" --author \"{author}\"";

    // שמירה בקובץ response file
    string rspFile = "build.rsp";
    File.WriteAllText(rspFile, command);

    Console.WriteLine($"\n✅ קובץ תגובה נוצר בהצלחה: {rspFile}");
    Console.WriteLine($"פקודה לשימוש: dotnet @{rspFile}");
});

// הוספה ל-root command שלך
rootCommand.AddCommand(createRspCommand);



