/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Klocman.Extensions;

namespace UninstallTools
{
    /// <summary>
    ///     The values of a certificate that a property table shows. The user interface gives each property its
    ///     shown name: see <see cref="AppPropertiesText.CertificatePropertyName" />.
    /// </summary>
    public class CertificateProperties
    {
        public CertificateProperties(X509Certificate2 baseCert)
        {
            BaseCert = baseCert;
        }

        private X509Certificate2 BaseCert { get; }

        public bool Archived => BaseCert.Archived;

        public string Extensions
            => string.Join(", ", BaseCert.Extensions.Cast<X509Extension>().Where(x => x.Oid != null).Select(x => x.Oid.FriendlyName).ToArray());

        public string FriendlyName => BaseCert.FriendlyName;

        public bool HasPrivateKey => BaseCert.HasPrivateKey;

        public string Issuer => BaseCert.Issuer;

        public string IssuerName => BaseCert.IssuerName.Format(false);

        public DateTime NotAfter => BaseCert.NotAfter;

        public DateTime NotBefore => BaseCert.NotBefore;

#pragma warning disable SYSLIB0027
#pragma warning disable SYSLIB0028
        public string PrivateKey => BaseCert.PrivateKey?.ToString();

        public string PublicKey => BaseCert.PublicKey.Key.SignatureAlgorithm;
#pragma warning restore SYSLIB0028
#pragma warning restore SYSLIB0027

        public string RawData => BaseCert.RawData.ToHexString();

        public string SerialNumber => BaseCert.SerialNumber;

        public string SignatureAlgorithm => BaseCert.SignatureAlgorithm.FriendlyName;

        public string Subject => BaseCert.Subject;

        public string SubjectName => BaseCert.SubjectName.Format(false);

        public string Thumbprint => BaseCert.Thumbprint;

        public int Version => BaseCert.Version;
    }
}
