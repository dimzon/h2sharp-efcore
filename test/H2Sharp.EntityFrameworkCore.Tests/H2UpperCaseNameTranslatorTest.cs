using H2Sharp.EntityFrameworkCore.Infrastructure;

namespace H2Sharp.EntityFrameworkCore;

public class H2UpperCaseNameTranslatorTest
{
    [Fact]
    public void Identifiers_fold_to_upper_case_but_enum_labels_keep_their_case()
    {
        var translator = H2UpperCaseNameTranslator.Instance;

        Assert.Equal("SOME_TABLE", translator.Translate("some_table"));
        Assert.Equal("SOME_TYPE", translator.TranslateTypeName("some_type"));
        Assert.Equal("Happy", translator.TranslateMemberName("Happy"));
    }
}
