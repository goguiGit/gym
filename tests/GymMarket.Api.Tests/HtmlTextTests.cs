using GymMarket.Application.UseCases.Exercises.Commands.ImportWgerExercises;
using Shouldly;

namespace GymMarket.Api.Tests;

public class HtmlTextTests
{
    [Fact]
    public void Converts_paragraphs_and_list_items_to_lines() =>
        HtmlText.ToPlainText("<p>Ponte de pie.</p><ol>\n<li>Baja.</li>\n<li>Sube &amp; repite.</li>\n</ol>")
            .ShouldBe("Ponte de pie.\n- Baja.\n- Sube & repite.");
}
