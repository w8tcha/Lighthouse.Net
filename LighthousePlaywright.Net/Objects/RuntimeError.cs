namespace LighthousePlaywright.Net.Objects;

/// <summary>
/// The error of an audit that Lighthouse could not run, e.g. because the page could not be loaded
/// (the server answered with an error status code, the url could not be resolved, ...).
/// </summary>
/// <remarks>
/// See https://github.com/GoogleChrome/lighthouse/blob/main/core/lib/lh-error.js for the codes.
/// </remarks>
public sealed class RuntimeError
{
    /// <summary>
    /// Gets or sets the code of the error, e.g. <c>ERRORED_DOCUMENT_REQUEST</c> or <c>DNS_FAILURE</c>.
    /// </summary>
    /// <value>The code.</value>
    public string Code { get; set; }

    /// <summary>
    /// Gets or sets the message of the error, e.g. "Lighthouse was unable to reliably load the page
    /// you requested. ... (Status code: 500)".
    /// </summary>
    /// <value>The message.</value>
    public string Message { get; set; }

    /// <summary>
    /// Returns the code and the message of the error.
    /// </summary>
    /// <returns>The code and the message.</returns>
    public override string ToString()
    {
        return $"{this.Code}: {this.Message}";
    }
}
