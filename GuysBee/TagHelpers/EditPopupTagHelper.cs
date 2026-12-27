using System.Text.Encodings.Web;
using GuysBee.Services;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace GuysBee.TagHelpers;

/// <summary>
/// Bouton « Modifier » qui ouvre son contenu dans une grande fenêtre (back-office).
/// Le formulaire placé à l'intérieur porte l'identifiant <c>form-id</c> ; le bouton « Enregistrer » reste visible en bas.
/// </summary>
[HtmlTargetElement("gb-edit-popup")]
public class EditPopupTagHelper : TagHelper
{
    private readonly HtmlEncoder _html;
    public EditPopupTagHelper(HtmlEncoder html) => _html = html;

    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string Heading { get; set; } = "";
    public string FormId { get; set; } = "";
    public string? SubmitLabel { get; set; }
    public string ButtonClass { get; set; } = "btn btn-warning gb-admin-modal-open";

    /// <summary>Page du site montrée par « Prévisualiser », avec la saisie en cours.</summary>
    public string? Preview { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var id = _html.Encode(Id);
        var heading = _html.Encode(Heading);
        var close = _html.Encode(SiteText.Pick("Fermer", "Close"));
        var submit = _html.Encode(SubmitLabel ?? SiteText.Pick("Enregistrer", "Save"));
        var draftButton = Preview is null ? "" : DraftButton(Preview);

        output.TagName = null;
        output.PreContent.SetHtmlContent($"""
            <button type="button" class="{_html.Encode(ButtonClass)}" id="{id}-open" data-bs-toggle="modal" data-bs-target="#{id}" aria-haspopup="dialog">{_html.Encode(Label)}<span class="visually-hidden"> : {heading}</span></button>
            <div class="modal fade gb-admin-modal" id="{id}" tabindex="-1" aria-labelledby="{id}-title" aria-hidden="true" data-bs-backdrop="static" data-gb-opener="{id}-open">
                <div class="modal-dialog modal-dialog-scrollable modal-fullscreen-lg-down">
                    <div class="modal-content">
                        <div class="modal-header">
                            <h2 class="modal-title h5" id="{id}-title">{heading}</h2>
                            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="{close}"></button>
                        </div>
                        <div class="modal-body">
            """);
        output.PostContent.SetHtmlContent($"""
                        </div>
                        <div class="modal-footer">
                            {draftButton}
                            <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">{close}</button>
                            <button type="submit" form="{_html.Encode(FormId)}" class="btn btn-warning">{submit}</button>
                        </div>
                    </div>
                </div>
            </div>
            """);
    }

    private string DraftButton(string url)
    {
        var preview = _html.Encode(SiteText.Pick("Prévisualiser", "Preview"));
        var edit = _html.Encode(SiteText.Pick("Continuer à modifier", "Keep editing"));
        return $"""<button type="button" class="btn btn-outline-dark gb-draft-toggle" data-gb-draft-toggle="{_html.Encode(url)}" aria-pressed="false" data-preview-label="{preview}" data-edit-label="{edit}">{preview}</button>""";
    }
}
