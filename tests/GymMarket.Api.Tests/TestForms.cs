namespace GymMarket.Api.Tests;

public static class TestForms
{
    public static MultipartFormDataContent Exercise(
        string? name = "Sentadilla", string? description = "Baja y sube.", string? language = "es",
        int? mainMuscleId = 10, int[]? secondaryMuscleIds = null, int? equipmentId = 3, string? level = null)
    {
        var form = new MultipartFormDataContent();
        void Add(string key, string? value)
        {
            if (value is not null) form.Add(new StringContent(value), key);
        }

        Add("name", name);
        Add("description", description);
        Add("language", language);
        Add("mainMuscleId", mainMuscleId?.ToString());
        Add("equipmentId", equipmentId?.ToString());
        Add("level", level);
        foreach (var id in secondaryMuscleIds ?? []) Add("secondaryMuscleIds", id.ToString());
        return form;
    }

    public static MultipartFormDataContent WithPhoto(this MultipartFormDataContent form, byte[] content, string fileName = "foto.png")
    {
        form.Add(new ByteArrayContent(content), "photos", fileName);
        return form;
    }

    public static MultipartFormDataContent WithGif(this MultipartFormDataContent form, byte[] content)
    {
        form.Add(new ByteArrayContent(content), "gif", "animacion.gif");
        return form;
    }

    public static MultipartFormDataContent WithRemoved(this MultipartFormDataContent form, int mediaId)
    {
        form.Add(new StringContent(mediaId.ToString()), "removeMediaIds");
        return form;
    }
}
