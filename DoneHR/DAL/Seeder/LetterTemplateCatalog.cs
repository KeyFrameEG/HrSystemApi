using DAL.Entities.Employees;

namespace DAL.Seeder
{
    public sealed record LetterTemplateEntry(LetterType Type, string Language, string Body);

    /// <summary>The starting template of every letter type in Arabic and English; HR edits them in the letters settings.</summary>
    public static class LetterTemplateCatalog
    {
        private const string ArabicHeading = "<p>التاريخ: {{issueDate}}<br>المرجع: {{reference}}</p><p>إلى: {{recipient}}</p>";
        private const string EnglishHeading = "<p>Date: {{issueDate}}<br>Ref: {{reference}}</p><p>To: {{recipient}}</p>";

        public static IReadOnlyList<LetterTemplateEntry> Templates { get; } =
        [
            new(LetterType.Offer, LetterLanguages.Arabic, ArabicHeading +
                "<h3>عرض عمل</h3><p>يسر {{companyName}} أن تعرض على السيد/ة <b>{{employeeName}}</b> وظيفة <b>{{position}}</b> في إدارة {{department}} اعتبارًا من {{hireDate}}.</p>"),
            new(LetterType.Offer, LetterLanguages.English, EnglishHeading +
                "<h3>Offer letter</h3><p>{{companyName}} is pleased to offer <b>{{employeeName}}</b> the position of <b>{{position}}</b> in {{department}}, starting on {{hireDate}}.</p>"),
            new(LetterType.SalaryCertificate, LetterLanguages.Arabic, ArabicHeading +
                "<h3>شهادة راتب</h3><p>تشهد {{companyName}} بأن السيد/ة <b>{{employeeName}}</b> (كود {{employeeCode}}) يعمل لديها بوظيفة <b>{{position}}</b> اعتبارًا من {{hireDate}}، ويتقاضى راتبًا قدره <b>{{salary}}</b>.</p><p>وقد أُعطيت هذه الشهادة بناءً على طلبه دون أدنى مسؤولية على الشركة.</p>"),
            new(LetterType.SalaryCertificate, LetterLanguages.English, EnglishHeading +
                "<h3>Salary certificate</h3><p>This is to certify that <b>{{employeeName}}</b> (ID {{employeeCode}}) has been working with {{companyName}} as <b>{{position}}</b> since {{hireDate}}, with a salary of <b>{{salary}}</b>.</p><p>This certificate is issued at the employee's request without any liability on the company.</p>"),
            new(LetterType.ExperienceCertificate, LetterLanguages.Arabic, ArabicHeading +
                "<h3>شهادة خبرة</h3><p>تشهد {{companyName}} بأن السيد/ة <b>{{employeeName}}</b> (كود {{employeeCode}}) عمل لديها بوظيفة <b>{{position}}</b> من {{hireDate}} حتى {{endDate}}.</p><p>وقد أُعطيت هذه الشهادة بناءً على طلبه دون أدنى مسؤولية على الشركة.</p>"),
            new(LetterType.ExperienceCertificate, LetterLanguages.English, EnglishHeading +
                "<h3>Experience certificate</h3><p>This is to certify that <b>{{employeeName}}</b> (ID {{employeeCode}}) worked with {{companyName}} as <b>{{position}}</b> from {{hireDate}} to {{endDate}}.</p><p>This certificate is issued at the employee's request without any liability on the company.</p>"),
            new(LetterType.Warning, LetterLanguages.Arabic, ArabicHeading +
                "<h3>إنذار</h3><p>السيد/ة <b>{{employeeName}}</b> (كود {{employeeCode}})، وظيفة {{position}}:</p><p>{{details}}</p><p>نأمل الالتزام وعدم التكرار.</p>"),
            new(LetterType.Warning, LetterLanguages.English, EnglishHeading +
                "<h3>Warning</h3><p><b>{{employeeName}}</b> (ID {{employeeCode}}), {{position}}:</p><p>{{details}}</p><p>We expect this not to happen again.</p>"),
            new(LetterType.Contract, LetterLanguages.Arabic, ArabicHeading +
                "<h3>عقد عمل</h3><p>تم الاتفاق بين {{companyName}} والسيد/ة <b>{{employeeName}}</b> على العمل بوظيفة <b>{{position}}</b> في إدارة {{department}} اعتبارًا من {{hireDate}}.</p>"),
            new(LetterType.Contract, LetterLanguages.English, EnglishHeading +
                "<h3>Employment contract</h3><p>{{companyName}} and <b>{{employeeName}}</b> agree on the position of <b>{{position}}</b> in {{department}}, starting on {{hireDate}}.</p>"),
        ];
    }
}
