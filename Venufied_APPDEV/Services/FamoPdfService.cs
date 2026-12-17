using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public class FamoPdfService : IFamoPdfService
    {
        // Soft maroon tint matching the official PUP FaMO form headers
        private const string HeaderFill = "#E6B8B8";
        private const string MaroonBorder = "#800000";

        public byte[] GenerateFamoPacketPdf(Booking booking)
        {
            return Document.Create(container =>
            {
                // PAGE 1: Official FaMO Venue Request Form (Sections 1 to 6)
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(22);
                    page.DefaultTextStyle(x => x.FontSize(7.5f).FontFamily("Arial"));

                    page.Content().Column(col => BuildPage1FamoForm(col, booking));
                });

                // PAGE 2: Joint Certification and Undertaking
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontFamily("Arial").LineHeight(1.25f));

                    page.Content().Column(col => BuildPage2JointCertification(col, booking));
                });
            }).GeneratePdf();
        }

        // PAGE 1: FaMO VENUE REQUEST FORM
        private static void BuildPage1FamoForm(ColumnDescriptor col, Booking booking)
        {
            col.Spacing(5);

            // Top Form Intro
            col.Item().Text(text =>
            {
                text.Span("FaMO Venue Request Form: ").Bold().FontSize(8.5f);
                text.Span("This Form is intended for filing a request for the use of venues within the ");
                text.Span("PUP Mabini Campus").Bold().Underline();
                text.Span(" and other ");
                text.Span("Campuses in Sta. Mesa only").Bold().Underline();
                text.Span(". Please fill out neatly and legibly. Indicate N/A in spaces not applicable.");
            });

            // SECTION 1: INFORMATION OF REQUESTING PARTY
            SectionHeader(col.Item(),
                "1. INFORMATION OF REQUESTING PARTY ",
                "After downloading this form, fill out with needed information. Make sure that the conduct of activity has been approved by your department head and the Joint Certification and Undertaking has been accomplished before proceeding to the next step.");

            col.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                void InfoCell(string label, string value)
                {
                    table.Cell().Border(0.5f).BorderColor(Colors.Black).Padding(4).Column(c =>
                    {
                        c.Item().Text(label).FontSize(7);
                        c.Item().PaddingTop(4).Text(value).Bold().FontSize(8);
                    });
                }

                InfoCell("Name of Requesting Party/Office/Organization:", OrNa(booking.RequestingPartyOrOrg));
                InfoCell("Name of Person-in-Charge of the Activity:", OrNa(booking.PersonInCharge));
                InfoCell("Position:", OrNa(booking.Position));
                InfoCell("Contact Numbers:", OrNa(booking.ContactNumber));
            });

            // SECTION 2: APPROVAL AND ENDORSEMENT OF ACTIVITY
            SectionHeader(col.Item(),
                "2. APPROVAL AND ENDORSEMENT OF ACTIVITY. ",
                "In this form, check Nature of Activity and have this endorsed by the concerned head. Next, attach form to the request letter addressed to the appropriate/concerned Vice President's Office for approval.");

            col.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn(3);
                });

                // Column Titles
                table.Cell().Border(0.5f).Padding(3).AlignCenter().Text("Nature of Activity").Bold();
                table.Cell().Border(0.5f).Padding(3).AlignCenter().Text("Endorsement").Bold();
                table.Cell().Border(0.5f).Padding(3).AlignCenter().Text("Approval").Bold();

                // Category 1: Administrative Office
                bool isAdmin = booking.NatureOfActivity == NatureOfActivity.AdministrativeOffice;
                table.Cell().Border(0.5f).Padding(4).Column(c =>
                {
                    c.Spacing(2);
                    DrawCheckbox(c.Item(), isAdmin, "Activity sponsored / initiated by:", boldLabel: true);
                    c.Item().PaddingLeft(12).Text("Specify if:").Bold();
                    c.Item().PaddingLeft(12).Element(e => DrawCheckbox(e, isAdmin, "Administrative Office"));
                    c.Item().PaddingTop(2).Text("Attachments: (1) Copy of the request for approval of the activity duly endorsed by the Office Director and approved by the concerned Vice President.").FontSize(6.5f).Italic();
                });
                EndorsementCell(table.Cell(), isAdmin ? booking.EndorserOrAdviserName : null, "Director");
                ApprovalCell(table.Cell(), isAdmin ? booking.ApproverName : null,
                    "Executive Vice President / VP for Planning & Finance / VP for Administration / VP for Student Affairs & Services (concerned sector)");

                // Category 2: Subject or Academic Program Requirement
                bool isAcad = booking.NatureOfActivity == NatureOfActivity.AcademicRequirement;
                table.Cell().Border(0.5f).Padding(4).Column(c =>
                {
                    c.Spacing(2);
                    DrawCheckbox(c.Item(), isAcad, "Subject or Academic Program Requirement", boldLabel: true);
                    c.Item().Text("Attachments: (1) Copy of the request for approval of the activity duly endorsed by the Dept. Chairperson and College Dean and approved by the Office of the Vice President for Academic Affairs; (2) Attach course/subject syllabus.").FontSize(6.5f).Italic();
                });
                DualEndorsementCell(
                    table.Cell(),
                    isAcad ? booking.EndorserOrAdviserName : null, "Department Chairperson",
                    isAcad ? booking.SecondaryEndorserName : null, "College Dean");
                ApprovalCell(table.Cell(), isAcad ? booking.ApproverName : null, "Vice President for Academic Affairs");

                // Category 3: Non-academic Activity of Student Organization
                bool isOrg = booking.NatureOfActivity == NatureOfActivity.StudentOrgNonAcademic;
                table.Cell().Border(0.5f).Padding(4).Column(c =>
                {
                    c.Spacing(2);
                    DrawCheckbox(c.Item(), isOrg, "Non-academic Activity of Student Organization", boldLabel: true);
                    c.Item().Text("Attachments: (1) Copy of the request for approval of the activity duly endorsed by the Office of Student Services (OSS) Director and approved by the Vice President for Student Affairs and Services.").FontSize(6.5f).Italic();
                });
                DualEndorsementCell(
                    table.Cell(),
                    isOrg ? booking.EndorserOrAdviserName : null, "Organization Adviser",
                    isOrg ? booking.SecondaryEndorserName : null, "OSS Director");
                ApprovalCell(table.Cell(), isOrg ? booking.ApproverName : null, "Vice President for Student Affairs & Services");

                // Category 4: Research, Extension and Development Activity
                bool isResearch = booking.NatureOfActivity == NatureOfActivity.ResearchOrExtension;
                table.Cell().Border(0.5f).Padding(4).Column(c =>
                {
                    c.Spacing(2);
                    DrawCheckbox(c.Item(), isResearch, "Research, Extension and Development Activity", boldLabel: true);
                    c.Item().Text("Attachments: (1) Copy of the request for approval of the activity duly endorsed by the Office Director and approved by the Vice President for Research and Extension.").FontSize(6.5f).Italic();
                });
                EndorsementCell(table.Cell(), isResearch ? booking.EndorserOrAdviserName : null, "Director");
                ApprovalCell(table.Cell(), isResearch ? booking.ApproverName : null, "Vice President for Research, Extension & Development");
            });

            // SECTION 3: SCHEDULING & ASSESSMENT OF FEES (AUTO-FILLED)
            SectionHeader(col.Item(),
                "3. SCHEDULING OF VENUE REQUESTED AND ASSESSMENT OF ELECTRICITY/ENERGY FEE AND VENUE RENTAL FEE\n",
                "Proceed to the Facility Management Office to schedule the activity and for the assessment of fees. After assessment, secure a Referral Slip.");

            string venueName = booking.Venue?.Name ?? $"Venue #{booking.VenueId}";
            string inclusiveDate = FormatInclusiveDate(booking);
            string inclusiveTime = FormatInclusiveTime(booking);

            col.Item().Border(0.5f).Padding(6).Column(c =>
            {
                c.Spacing(5);
                c.Item().AlignCenter().Text("(To be filled out by FaMO Personnel)").Italic().FontSize(7);

                // Row 1: Venue, Date, Time
                c.Item().Row(row =>
                {
                    row.Spacing(8);
                    row.RelativeColumn(4).Text(t => { t.Span("Target Venue: "); t.Span(venueName).Bold().Underline(); });
                    row.RelativeColumn(3).Text(t => { t.Span("Date: "); t.Span(inclusiveDate).Bold().Underline(); });
                    row.RelativeColumn(3).Text(t => { t.Span("Inclusive Time: "); t.Span(inclusiveTime).Bold().Underline(); });
                });

                // Row 2: Fees (Uses FAMO's assessed rental fee if set, otherwise the user's estimate)
                decimal? displayRentalFee = booking.AssessedVenueRentalFee ?? booking.EstimatedVenueRentalFee;
                c.Item().Row(row =>
                {
                    row.Spacing(8);
                    row.RelativeColumn().Text(t => { t.Span("Electricity/Energy Fee: Php "); t.Span(FormatFee(booking.AssessedEnergyFee)).Bold().Underline(); });
                    row.RelativeColumn().Text(t => { t.Span("Venue Rental Fee: Php "); t.Span(FormatFee(displayRentalFee)).Bold().Underline(); });
                    row.RelativeColumn().Text(t => { t.Span("Total Fees: Php "); t.Span(FormatFee(booking.FinalTotalFee)).Bold().Underline(); });
                });

                // Row 3: Assessed by / Approved by
                c.Item().PaddingTop(8).Row(row =>
                {
                    row.Spacing(20);
                    row.RelativeColumn().AlignCenter().Column(sig =>
                    {
                        sig.Item().Text("Assessed by: _____________________________");
                        sig.Item().AlignCenter().Text("FaMO Personnel").FontSize(7);
                    });
                    row.RelativeColumn().AlignCenter().Column(sig =>
                    {
                        sig.Item().Text("Approved by: _____________________________");
                        sig.Item().AlignCenter().Text("FaMO Director").FontSize(7);
                    });
                });

                // Waivers block
                c.Item().PaddingTop(4).AlignCenter().Text(t =>
                {
                    t.Span("IF APPLICABLE ONLY ").Bold();
                    t.Span("[Activities exempted from fees need not undergo this step]").Italic();
                });

                c.Item().Row(row =>
                {
                    row.RelativeColumn().PaddingLeft(60).Element(e => DrawCheckbox(e, booking.IsVenueRentalWaived, "Venue Rental Waived"));
                    row.RelativeColumn().PaddingLeft(30).Element(e => DrawCheckbox(e, booking.IsEnergyFeeWaived, "Energy Fee Waived"));
                });

                c.Item().PaddingTop(6).Row(row =>
                {
                    row.Spacing(20);
                    row.RelativeColumn().AlignCenter().Column(sig =>
                    {
                        sig.Item().Text("Endorsed by: _____________________________");
                        sig.Item().AlignCenter().Text("Vice President").FontSize(7);
                    });
                    row.RelativeColumn().AlignCenter().Column(sig =>
                    {
                        sig.Item().Text(t => { t.Span("Approved by: "); t.Span("DR. MANUEL M. MUHI").Bold().Underline(); });
                        sig.Item().AlignCenter().Text("University President").FontSize(7);
                    });
                });

                c.Item().AlignCenter().Text("*Important Note: In case of waived fees, proceed immediately to Confirmation of Venue Reservation.").FontSize(6.5f).Italic().Underline();
            });

            // SECTIONS 4 & 5: ORDER OF PAYMENT & CASHIER
            SectionHeader(col.Item(),
                "4. SECURE ORDER OF PAYMENT FROM THE ACCOUNTING OFFICE ",
                "Present Referral Slip to the Accounting Office.\n5. PAY THE ASSESSED FEES AT THE FUND MANAGEMENT OFFICE (CASHIER'S OFFICE) — Pay fees and write your official receipt details below.");

            // Filled in once the user submits their Official Receipt. Blank line until then
            string receiptDetails = string.IsNullOrWhiteSpace(booking.OfficialReceiptNumber)
                ? "______________________________________"
                : $"{booking.OfficialReceiptNumber} / {booking.OfficialReceiptDate:MMMM dd, yyyy}";

            col.Item().Border(0.5f).Padding(5).AlignCenter().Text(t =>
            {
                t.Span("PUP Official Receipt Details: ");
                t.Span(receiptDetails).Bold().Underline();
                t.Span(" (O.R. Number and Date)");
            });

            // SECTION 6: CONFIRMATION OF VENUE RESERVATION
            SectionHeader(col.Item(),
                "6. CONFIRMATION OF VENUE RESERVATION\n",
                "Submit duly accomplished form and photocopy of Official Receipt (if applicable) to the FaMO to confirm the venue reservation, and for monitoring.");

            // Ticked and dated once FAMO confirms the booking (its last update is the confirmation)
            bool isConfirmed = booking.Status == BookingStatus.Confirmed;
            string confirmedDate = isConfirmed && booking.UpdatedAtUtc.HasValue
                ? DateTime.SpecifyKind(booking.UpdatedAtUtc.Value, DateTimeKind.Utc).ToLocalTime().ToString("MMMM dd, yyyy")
                : "___________________";

            col.Item().Border(0.5f).Padding(6).Row(row =>
            {
                row.Spacing(10);
                row.RelativeColumn(3).Element(e => DrawCheckbox(e, isConfirmed, "Reservation Confirmed"));
                row.RelativeColumn(4).AlignCenter().Column(sig =>
                {
                    sig.Item().Text("Confirmed by: ___________________________");
                    sig.Item().AlignCenter().Text("FaMO Personnel").FontSize(7);
                });
                row.RelativeColumn(3).Text(t => { t.Span("Date: "); t.Span(confirmedDate).Bold().Underline(); });
            });
        }

        // PAGE 2: JOINT CERTIFICATION AND UNDERTAKING
        private static void BuildPage2JointCertification(ColumnDescriptor col, Booking booking)
        {
            col.Spacing(10);

            string venueName = booking.Venue?.Name ?? $"Venue #{booking.VenueId}";
            string inclusiveDate = FormatInclusiveDate(booking);
            string inclusiveTime = FormatInclusiveTime(booking);

            col.Item().AlignCenter().Text("JOINT CERTIFICATION AND UNDERTAKING").Bold().FontSize(11);

            col.Item().Text(text =>
            {
                text.Span("Pursuant to ");
                text.Span("Executive Order Number 35, Series of 2024 on Revised Policies and Guidelines on the Use of University Facilities").Bold();
                text.Span(", on requests for waiver of facilities rental and energy fees, and ");
                text.Span("Memorandum Order Number 42, Series of 2013 on Policy on Solicitation and Acceptance of Donations").Bold();
                text.Span(", we, the undersigned, attest to have full knowledge of the nature and objectives of the activity entitled ");
                text.Span($" {OrNa(booking.EventTitle)} ").Bold().Underline();
                text.Span(" to be held at ");
                text.Span($" {venueName} ").Bold().Underline();
                text.Span(" (venue) scheduled on (inclusive date) ");
                text.Span($" {inclusiveDate} ").Bold().Underline();
                text.Span(" from (inclusive time) ");
                text.Span($" {inclusiveTime} ").Bold().Underline();
                text.Span(".");
            });

            col.Item().Text("We also certify that the following shall be strictly followed and complied with during the entire event duration:");

            col.Item().Text(text =>
            {
                text.Span("1. Submission of proof of compliance with the policies/procedures of the Resource Generation Office regarding Fund Raising Activities. ");
                text.Span("(In case fees, dues or any other form of payment shall be charged against or collected from the participants/students by the event organizer/s.)").Italic().Underline();
            });

            col.Item().Text(text =>
            {
                text.Span("2. Submission of proof of compliance with Memorandum Order Number 42, Series 2013 on Policy on Solicitation and Acceptance of Donations. ");
                text.Span("(If the event organizer engages in any form of solicitation or accepts donations in any form from event sponsor/s.)").Italic().Underline();
            });

            col.Item().Column(c =>
            {
                c.Spacing(3);
                c.Item().Text("3. Unless allowed by the University (thru a written permission as proof), event organizer/s, participants and sponsor/s (private company/ non-PUPian) shall not engage in:");
                c.Item().PaddingLeft(20).Text("a. any form of product selling;");
                c.Item().PaddingLeft(20).Text("b. any form of product promotional activity like free product sampling;");
                c.Item().PaddingLeft(20).Text("c. distribution of flyers, brochures and other paraphernalia for product and/or company promotion or advertisement; and");
                c.Item().PaddingLeft(20).Text("d. display and promotion of company name and/or products thru audio and/or video recording, tarpaulin, standee, and the like.");
            });

            col.Item().Text("We understand that as FACULTY MEMBER/EMPLOYEE violation of the foregoing constitutes Gross Insubordination and/or Conduct prejudicial to the best interest of the service which are grave offenses punishable by suspension of six (6) months and one (1) day to one (1) year for the first offense and dismissal from the service for the second offense;");

            col.Item().Text("We understand that as STUDENT/S violation of the foregoing constitutes unauthorized use of school facilities (Sec. 2.9, Title 9, PUP Student Handbook) and non-observance of University Rules (Sec. 4, Title 9, PUP Student Handbook) and shall be dealt with accordingly.");

            col.Item().PaddingTop(4)
                .Text("IN WITNESS WHEREOF, we affix our respective signatures below, this _____ day of ______________, 20___ in the Polytechnic University of the Philippines, Sta. Mesa, Manila.");

            // 4 Pre-filled Signatory Lines
            col.Item().PaddingTop(14).Column(sigs =>
            {
                sigs.Spacing(18);
                SignatureBlock(sigs.Item(), booking.EventHeadOrganizerName, "(Printed Name and Signature of the Event Head Organizer)");
                SignatureBlock(sigs.Item(), booking.FacultyAdviserName, "(Printed Name and Signature of Faculty Adviser/Subject Instructor)");
                SignatureBlock(sigs.Item(), booking.DepartmentChairpersonName, "(Printed Name and Signature of the Department Chairperson)");
                SignatureBlock(sigs.Item(), booking.CollegeDeanName, "(Printed Name and Signature of the College Dean)");
            });

            col.Item().PaddingTop(12)
                .Text("SUBSCRIBED AND SWORN to before me this _____ day of ______________, 20___ in the City of Manila.");

            col.Item().PaddingTop(18).AlignRight().Column(legal =>
            {
                legal.Item().AlignCenter().Text("______________________________________________");
                legal.Item().AlignCenter().Text("Chief, Office of the University Legal Counsel");
            });
        }

        // SMALL REUSABLE LAYOUT HELPERS  
        private static void SectionHeader(IContainer container, string boldTitle, string subtitle)
        {
            container.Background(HeaderFill)
                .Border(0.75f).BorderColor(MaroonBorder)
                .PaddingVertical(3).PaddingHorizontal(5)
                .Text(text =>
                {
                    text.Span(boldTitle).Bold().FontSize(7.5f);
                    text.Span(subtitle).FontSize(7);
                });
        }

        private static void DrawCheckbox(IContainer container, bool isChecked, string label, bool boldLabel = false)
        {
            container.Row(row =>
            {
                row.Spacing(4);
                row.AutoItem().PaddingTop(1).Width(8).Height(8).Border(0.75f).BorderColor(Colors.Black)
                    .AlignCenter().AlignMiddle()
                    .Text(isChecked ? "X" : "").FontSize(6).Bold();
                var span = row.RelativeItem().Text(label);
                if (boldLabel) span.Bold();
            });
        }

        private static void EndorsementCell(IContainer container, string? name, string roleLabel)
        {
            container.Border(0.5f).Padding(4).Column(c =>
            {
                c.Item().Text("Endorsed by: (Printed Name, Signature, and Date)").FontSize(6.5f);
                c.Item().PaddingTop(12).AlignCenter().Text(string.IsNullOrWhiteSpace(name) ? "" : name).Bold().FontSize(7.5f);
                c.Item().BorderBottom(0.5f).PaddingBottom(1);
                c.Item().PaddingTop(1).Text(roleLabel).FontSize(6.5f);
            });
        }

        private static void DualEndorsementCell(
            IContainer container,
            string? firstName, string firstRole,
            string? secondName, string secondRole)
        {
            container.Border(0.5f).Padding(4).Column(c =>
            {
                c.Item().Text("Endorsed by: (Printed Name, Signature, and Date)").FontSize(6.5f);

                // First Endorser Line
                c.Item().PaddingTop(8).AlignCenter().Text(string.IsNullOrWhiteSpace(firstName) ? "" : firstName).Bold().FontSize(7.5f);
                c.Item().BorderBottom(0.5f).PaddingBottom(1);
                c.Item().PaddingTop(1).Text(firstRole).FontSize(6.5f);

                // Second Endorser Line
                c.Item().PaddingTop(10).AlignCenter().Text(string.IsNullOrWhiteSpace(secondName) ? "" : secondName).Bold().FontSize(7.5f);
                c.Item().BorderBottom(0.5f).PaddingBottom(1);
                c.Item().PaddingTop(1).Text(secondRole).FontSize(6.5f);
            });
        }

        private static void ApprovalCell(IContainer container, string? name, string roleLabel)
        {
            container.Border(0.5f).Padding(4).Column(c =>
            {
                c.Item().Text("Approved by:").FontSize(6.5f);
                c.Item().PaddingTop(12).AlignCenter().Text(string.IsNullOrWhiteSpace(name) ? "" : name).Bold().FontSize(7.5f);
                c.Item().BorderBottom(0.5f).PaddingBottom(1);
                c.Item().PaddingTop(1).Text(roleLabel).FontSize(6.5f);
            });
        }

        private static void SignatureBlock(IContainer container, string? name, string caption)
        {
            container.AlignCenter().Width(340).Column(c =>
            {
                c.Item().AlignCenter().Text(OrNa(name)).Bold().FontSize(9.5f);
                c.Item().BorderBottom(0.75f).BorderColor(Colors.Black).PaddingBottom(2);
                c.Item().PaddingTop(2).AlignCenter().Text(caption).FontSize(8.5f);
            });
        }

        private static string OrNa(string? value) =>
            string.IsNullOrWhiteSpace(value) ? "N/A" : value.Trim();

        private static string FormatFee(decimal? amount) =>
            amount.HasValue ? amount.Value.ToString("N2") : "__________";

        private static string FormatInclusiveDate(Booking b) =>
            b.StartDateTime.Date == b.EndDateTime.Date
                ? b.StartDateTime.ToString("MMMM dd, yyyy")
                : $"{b.StartDateTime:MMMM dd, yyyy} - {b.EndDateTime:MMMM dd, yyyy}";

        private static string FormatInclusiveTime(Booking b) =>
            $"{b.StartDateTime:hh:mm tt} - {b.EndDateTime:hh:mm tt}";
    }
}