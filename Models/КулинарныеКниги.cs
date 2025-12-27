using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class КулинарныеКниги
{
    public int IdКниги { get; set; }

    public int IdПользователя { get; set; }

    public string НазваниеКниги { get; set; } = null!;

    public string? ОписаниеКниги { get; set; }

    public string? ОбложкаКниги { get; set; }

    public DateTime? ДатаСозданияКниги { get; set; }

    public virtual Пользователи IdПользователяNavigation { get; set; } = null!;

    public virtual ICollection<РецептыВКнигах> РецептыВКнигахs { get; set; } = new List<РецептыВКнигах>();
}
