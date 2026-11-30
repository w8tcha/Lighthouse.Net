using System.Collections.Generic;

namespace LighthousePlaywright.Net.Objects;

/// <summary>
/// Class AuditRequest. This class cannot be inherited.
/// </summary>
public sealed class AuditRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuditRequest"/> class.
    /// </summary>
    /// <param name="urlWithProtocol">The URL with protocol.</param>
    /// <exception cref="ArgumentNullException">urlWithProtocol</exception>
    /// <exception cref="ArgumentException">Url must contain protocol - urlWithProtocol</exception>
    public AuditRequest(string urlWithProtocol)
    {
        if (string.IsNullOrEmpty(urlWithProtocol))
        {
            throw new ArgumentNullException(nameof(urlWithProtocol));
        }

        if (!urlWithProtocol.StartsWith("http"))
        {
            throw new ArgumentException("Url must contain protocol", nameof(urlWithProtocol));
        }

        this.Url = urlWithProtocol;
    }

    /// <summary>
    /// Gets the URL.
    /// </summary>
    /// <value>The URL.</value>
    public string Url { get; }

    /// <summary>
    /// The maximum amount of time to wait for a page to load in ms
    /// </summary>
    public int? MaxWaitForLoad { get; set; }

    /// <summary>
    /// List of URL patterns to block
    /// </summary>
    public IEnumerable<string> BlockedUrlPatterns { get; set; }

    /// <summary>
    /// Flag indicating that the browser storage should not be reset for the audit
    /// </summary>
    public bool? DisableStorageReset { get; set; }

    /// <summary>
    /// Flag indicating that there shouldn't be any emulation during the run
    /// </summary>
    public bool? DisableDeviceEmulation { get; set;}

    /// <summary>
    /// The form factor the emulation should use
    /// </summary>
    public FormFactor? EmulatedFormFactor { get; set; }

    /// <summary>
    /// Only run the specified categories. Available categories: accessibility, best-practices, performance, pwa, seo
    /// </summary>
    public IEnumerable<Category> OnlyCategories {get; set;}

    /// <summary>
    /// The path of a Playwright storage state file (written by <c>BrowserContext.StorageStateAsync</c>),
    /// to audit a page as a logged-in user. The cookies of the file are added to the browser before the audit.
    /// </summary>
    /// <remarks>
    /// Lighthouse clears the cookies of the audited origin before the audit, so <see cref="DisableStorageReset"/>
    /// defaults to <c>true</c> when a storage state is set.
    /// </remarks>
    public string StorageState { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [enable logging].
    /// </summary>
    /// <value><c>true</c> if [enable logging]; otherwise, <c>false</c>.</value>
    public bool EnableLogging { get; set; }

    /// <summary>
    /// Enum FormFactor
    /// </summary>
    public enum FormFactor : byte
    {
        /// <summary>
        /// The mobile
        /// </summary>
        Mobile,

        /// <summary>
        /// The desktop
        /// </summary>
        Desktop,

        /// <summary>
        /// The none
        /// </summary>
        None
    }
}