# Third-party notices

InfraSpecKit の [MIT ライセンス](LICENSE) は本体に適用されます。以下は、ソリューションで復元する NuGet パッケージの著作権表示とライセンスです。テスト専用の依存も含みます。用途、参照区分、各版の配布元は同じリビジョンのソースにある `docs/dependencies.md` を参照してください。

## Self-contained distributions

The table includes test dependencies. To check which packages a specific build uses, see the dependency inventory at the source commit recorded in the distribution manifest or NuGet repository metadata.

The standalone archives include Microsoft.NETCore.App for the target operating system and architecture. See DOTNET-LICENSE.txt and DOTNET-THIRD-PARTY-NOTICES.txt in each archive for the license and notices from that exact runtime pack. The distribution manifest records the runtime version per target. The framework-dependent .NET Tool does not bundle that runtime.

## Packages

<!-- nuget:begin -->
| Package | Version | License | Attribution |
| --- | --- | --- | --- |
| Azure.Core | 1.53.0 | MIT | [azure-sdk](#azure-sdk) |
| Azure.Identity | 1.21.0 | MIT | [azure-sdk](#azure-sdk) |
| ClosedXML.Parser | 2.0.0 | MIT | [closedxml](#closedxml) |
| ClosedXML | 0.105.1 | MIT | [closedxml](#closedxml) |
| DocumentFormat.OpenXml.Framework | 3.1.1 | MIT | [open-xml-sdk](#open-xml-sdk) |
| DocumentFormat.OpenXml | 3.1.1 | MIT | [open-xml-sdk](#open-xml-sdk) |
| ExcelNumberFormat | 1.1.0 | MIT | [excel-number-format](#excel-number-format) |
| Humanizer.Core | 3.0.1 | MIT | [humanizer](#humanizer) |
| Json.More.Net | 2.2.0 | MIT | [json-everything](#json-everything) |
| JsonPath.Net | 2.2.0 | MIT | [json-everything](#json-everything) |
| JsonPointer.Net | 6.0.1 | MIT | [json-everything](#json-everything) |
| JsonSchema.Net | 8.0.5 | MIT | [json-everything](#json-everything) |
| Microsoft.ApplicationInsights | 2.23.0 | MIT | [application-insights](#application-insights) |
| Microsoft.Bcl.AsyncInterfaces | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.Diagnostics.Abstractions | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.FileProviders.Abstractions | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.Logging.Abstractions | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.Options | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Extensions.Primitives | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| Microsoft.Identity.Client.Extensions.Msal | 4.83.1 | MIT | [microsoft-identity](#microsoft-identity) |
| Microsoft.Identity.Client | 4.83.1 | MIT | [microsoft-identity](#microsoft-identity) |
| Microsoft.IdentityModel.Abstractions | 8.14.0 | MIT | [microsoft-identity](#microsoft-identity) |
| Microsoft.Testing.Extensions.Telemetry | 2.5.3 | MIT | [testfx](#testfx) |
| Microsoft.Testing.Extensions.TrxReport.Abstractions | 2.5.3 | MIT | [testfx](#testfx) |
| Microsoft.Testing.Platform.MSBuild | 2.5.3 | MIT | [testfx](#testfx) |
| Microsoft.Testing.Platform | 2.5.3 | MIT | [testfx](#testfx) |
| Microsoft.Win32.Registry | 5.0.0 | MIT | [dotnet-runtime](#dotnet-runtime) |
| RBush.Signed | 4.0.0 | MIT | [rbush](#rbush) |
| SixLabors.Fonts | 1.0.0 | Apache-2.0 | [six-labors-fonts](#six-labors-fonts) |
| System.ClientModel | 1.10.0 | MIT | [azure-sdk](#azure-sdk) |
| System.CommandLine | 3.0.1 | MIT | [command-line](#command-line) |
| System.IO.Packaging | 8.0.1 | MIT | [dotnet-runtime](#dotnet-runtime) |
| System.Memory.Data | 10.0.3 | MIT | [dotnet-runtime](#dotnet-runtime) |
| System.Security.AccessControl | 6.0.1 | MIT | [dotnet-runtime](#dotnet-runtime) |
| System.Security.Cryptography.ProtectedData | 4.5.0 | MIT | [dotnet-runtime](#dotnet-runtime) |
| YamlDotNet | 18.1.2 | MIT | [yaml](#yaml) |
| xunit.analyzers | 2.4.0 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.assert | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.common | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.core.mtp-v2 | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.extensibility.core | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.mtp-v2 | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.runner.common | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
| xunit.v3.runner.inproc.console | 4.0.4 | Apache-2.0 | [xunit](#xunit) |
<!-- nuget:end -->

## Attributions

### closedxml

- [ClosedXML](https://github.com/ClosedXML/ClosedXML/blob/b4ebe47bd3ecebf8480dea7422188d16b35b9d9a/LICENSE) — MIT, Copyright (c) 2016 ClosedXML
- [ClosedXML.Parser](https://github.com/ClosedXML/ClosedXML.Parser/blob/658973aeedc2fe289e0ccba2bb9959f67692ded5/LICENSE.txt) — MIT, Copyright (c) 2023, Jan Havlíček
- [Embedded CarlitoBare font resources](https://github.com/ClosedXML/ClosedXML/tree/b4ebe47bd3ecebf8480dea7422188d16b35b9d9a/ClosedXML/Graphics/Fonts) — Copyright 2013 The Carlito Project Authors. See [OFL-1.1](#ofl-11) below.

### open-xml-sdk

[DocumentFormat.OpenXml and DocumentFormat.OpenXml.Framework](https://github.com/dotnet/Open-XML-SDK/blob/f9e6ad7524e22b6b1f932deabc9055201b7870c0/LICENSE) — MIT

- Copyright (c) .NET Foundation and Contributors
- © Microsoft Corporation. All rights reserved.
- [Additional notices](https://github.com/dotnet/Open-XML-SDK/blob/f9e6ad7524e22b6b1f932deabc9055201b7870c0/NOTICE) — Newtonsoft.Json, MIT, Copyright (c) 2007 James Newton-King. StyleCopAnalyzers, MIT, Copyright (c) Tunnel Vision Laboratories, LLC.

### excel-number-format

[ExcelNumberFormat](https://github.com/andersnm/ExcelNumberFormat/blob/38c6a71919ad3895e3ba61d7a888012670d26303/LICENSE) — MIT, Copyright (c) 2017 andersnm

### rbush

[RBush.Signed](https://github.com/viceroypenguin/RBush/blob/b8690322abac35d835baa2fdca4a3918ed77a910/LICENSE) — MIT

- Copyright (c) 2017 viceroypenguin
- Copyright © 2017-2024 Turning Code, LLC (and others)

### six-labors-fonts

[SixLabors.Fonts 1.0.0](https://github.com/SixLabors/Fonts/blob/32bef42997adb10268369ca149777f00e4241ce9/LICENSE) — Apache-2.0, Copyright © Six Labors

特記した追加の告知を含め、共通する条文は末尾の [MIT](#mit) と [Apache-2.0](#apache-20) にまとめています。

### command-line

[System.CommandLine](https://github.com/dotnet/dotnet/blob/d203efbcc95e6e682202de9bfe890a1bfd20a3f9/src/command-line-api/LICENSE.md) — MIT

- Copyright © .NET Foundation and Contributors. All rights reserved.
- © Microsoft Corporation. All rights reserved.

### humanizer

[Humanizer.Core](https://github.com/Humanizr/Humanizer/blob/6e54d3786f4c4fe2cf665fa41d74a6e79bf9a85f/license.txt) — MIT

- Copyright (c) .NET Foundation and Contributors
- [Inflector](https://github.com/srkirkland/Inflector) — MIT, Copyright (c) 2013 Scott Kirkland
- [ByteSize](https://github.com/omar/ByteSize) — MIT, Copyright (c) 2013-2014 Omar Khudeira (http://omar.io)

### json-everything

Json.More.Net, [JsonPath.Net](https://github.com/json-everything/json-everything/blob/f53d4d27eeed6a73d377bf4188175f0b8a46f856/LICENSE), JsonPointer.Net, JsonSchema.Net — MIT

Copyright (c) .NET Foundation and Contributors

各パッケージに含まれる `LICENSE` に基づきます。別バージョンの配布条件については [ADR 0002](docs/adr/0002-validation.md) を参照してください。

### yaml

[YamlDotNet](https://github.com/YamlDotNet/YamlDotNet/blob/96e95091cd4f554fe0e6b5adfdd78032aed87272/LICENSE.txt) — MIT

- Copyright (c) 2008, 2009, 2010, 2011, 2012, 2013, 2014 Antoine Aubry and contributors
- [libyaml](https://github.com/YamlDotNet/YamlDotNet/blob/96e95091cd4f554fe0e6b5adfdd78032aed87272/LICENSE-libyaml) — MIT, Copyright (c) 2006 Kirill Simonov

### application-insights

[Microsoft.ApplicationInsights](https://github.com/Microsoft/ApplicationInsights-dotnet/blob/2faa7e8b157a431daa2e71785d68abd5fa817b53/LICENSE) — MIT

- Copyright (c) 2015 Microsoft
- © Microsoft Corporation. All rights reserved.

### azure-sdk

Azure.Identity, Azure.Core, System.ClientModel — MIT

Copyright (c) 2015 Microsoft. © Microsoft Corporation. All rights reserved.

- Azure.Identity [license](https://github.com/Azure/azure-sdk-for-net/blob/f7400e4471111bf7f2154834022786119acbdd77/LICENSE.txt) · [notices](https://github.com/Azure/azure-sdk-for-net/blob/f7400e4471111bf7f2154834022786119acbdd77/NOTICE.txt)
- Azure.Core [license](https://github.com/Azure/azure-sdk-for-net/blob/c94768fafa4dd93eef9f7c90c92522434fcedb32/LICENSE.txt) · [notices](https://github.com/Azure/azure-sdk-for-net/blob/c94768fafa4dd93eef9f7c90c92522434fcedb32/NOTICE.txt)
- System.ClientModel [license](https://github.com/Azure/azure-sdk-for-net/blob/6b41983be6c45a7439db0b25f0c0874d7c867ed9/LICENSE.txt) · [notices](https://github.com/Azure/azure-sdk-for-net/blob/6b41983be6c45a7439db0b25f0c0874d7c867ed9/NOTICE.txt)

### microsoft-identity

[Microsoft.Identity.Client, Microsoft.Identity.Client.Extensions.Msal](https://github.com/AzureAD/microsoft-authentication-library-for-dotnet/blob/d5d7de6b103f0d9dd7bca9bf13cbb9f3da37bc9f/LICENSE), [Microsoft.IdentityModel.Abstractions](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/c8f7d87bcda35557a68f6cb9c55856a2ee733856/LICENSE.txt) — MIT

Copyright (c) Microsoft Corporation. All rights reserved.

[IdentityModel upstream notices](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/c8f7d87bcda35557a68f6cb9c55856a2ee733856/NOTICE.html)

### dotnet-runtime

Microsoft.Bcl.AsyncInterfaces, Microsoft.Win32.Registry, System.Security.AccessControl, [System.IO.Packaging](https://github.com/dotnet/runtime/blob/81cabf2857a01351e5ab578947c7403a5b128ad1/LICENSE.TXT) — MIT

[Additional upstream notices for System.IO.Packaging](https://github.com/dotnet/runtime/blob/81cabf2857a01351e5ab578947c7403a5b128ad1/THIRD-PARTY-NOTICES.TXT)

- Copyright (c) .NET Foundation and Contributors. All rights reserved.
- © Microsoft Corporation. All rights reserved.

パッケージに同梱される `THIRD-PARTY-NOTICES.TXT` の原文も参照してください。

- Microsoft.Bcl.AsyncInterfaces, Microsoft.Extensions.* and System.Memory.Data [license](https://github.com/dotnet/dotnet/blob/c2435c3e0f46de784341ac3ed62863ce77e117b4/src/runtime/LICENSE.TXT) · [notices](https://github.com/dotnet/dotnet/blob/c2435c3e0f46de784341ac3ed62863ce77e117b4/src/runtime/THIRD-PARTY-NOTICES.TXT)
- System.Security.Cryptography.ProtectedData [license](https://github.com/dotnet/corefx/blob/30ab651fcb4354552bd4891619a0bdd81e0ebdbf/LICENSE.TXT) · [notices](https://github.com/dotnet/corefx/blob/30ab651fcb4354552bd4891619a0bdd81e0ebdbf/THIRD-PARTY-NOTICES.TXT)
- [Microsoft.Win32.Registry](https://github.com/dotnet/runtime/blob/cf258a14b70ad9069470a108f13765e0e5988f51/THIRD-PARTY-NOTICES.TXT)
- [System.Security.AccessControl](https://github.com/dotnet/runtime/blob/189fbbd88d97dd6d65515ba2da05b62eab4e5039/THIRD-PARTY-NOTICES.TXT)

### testfx

[Microsoft.Testing.Platform and extensions](https://github.com/microsoft/testfx/blob/0b1d8b5f7b2186835e2cf26292f3478f7cca087e/LICENSE) — MIT

- Copyright (c) Microsoft Corporation. All rights reserved.
- © Microsoft Corporation. All rights reserved.

[Additional upstream notices for TestFX](https://github.com/microsoft/testfx/blob/0b1d8b5f7b2186835e2cf26292f3478f7cca087e/THIRD-PARTY-NOTICES.TXT)

### xunit

[xUnit.net v3](https://github.com/xunit/xunit/blob/bc682a75656bb3858e8726ac8e219c256943d5ea/LICENSE) and [xunit.analyzers](https://github.com/xunit/xunit.analyzers/blob/d0bada724e431e0df9f1ad6058180c77e7e8b630/LICENSE) — Apache-2.0

- Copyright (C) .NET Foundation
- Copyright (c) .NET Foundation and Contributors. All Rights Reserved

上流の LICENSE には次の MIT コードについても記載があります。

- MSBuild (ConsoleHelper.cs) — Copyright (c) .NET Foundation and contributors
- Roslyn SDK (XunitVerifier.cs in analyzer tests) — Copyright (c) .NET Foundation and Contributors. All rights reserved.

## OFL-1.1

[Carlito font license](https://github.com/googlefonts/carlito/blob/0407d5b011b560236078b9778e8341c5e4d46fa4/OFL.txt)

~~~text
Copyright 2013 The Carlito Project Authors (https://github.com/googlefonts/carlito), with Reserved Font Name "Carlito"


This Font Software is licensed under the SIL Open Font License, Version 1.1.
This license is copied below, and is also available with a FAQ at:
https://scripts.sil.org/OFL


-----------------------------------------------------------
SIL OPEN FONT LICENSE Version 1.1 - 26 February 2007
-----------------------------------------------------------

PREAMBLE
The goals of the Open Font License (OFL) are to stimulate worldwide
development of collaborative font projects, to support the font creation
efforts of academic and linguistic communities, and to provide a free and
open framework in which fonts may be shared and improved in partnership
with others.

The OFL allows the licensed fonts to be used, studied, modified and
redistributed freely as long as they are not sold by themselves. The
fonts, including any derivative works, can be bundled, embedded,
redistributed and/or sold with any software provided that any reserved
names are not used by derivative works. The fonts and derivatives,
however, cannot be released under any other type of license. The
requirement for fonts to remain under this license does not apply
to any document created using the fonts or their derivatives.

DEFINITIONS
"Font Software" refers to the set of files released by the Copyright
Holder(s) under this license and clearly marked as such. This may
include source files, build scripts and documentation.

"Reserved Font Name" refers to any names specified as such after the
copyright statement(s).

"Original Version" refers to the collection of Font Software components as
distributed by the Copyright Holder(s).

"Modified Version" refers to any derivative made by adding to, deleting,
or substituting -- in part or in whole -- any of the components of the
Original Version, by changing formats or by porting the Font Software to a
new environment.

"Author" refers to any designer, engineer, programmer, technical
writer or other person who contributed to the Font Software.

PERMISSION & CONDITIONS
Permission is hereby granted, free of charge, to any person obtaining
a copy of the Font Software, to use, study, copy, merge, embed, modify,
redistribute, and sell modified and unmodified copies of the Font
Software, subject to the following conditions:

1) Neither the Font Software nor any of its individual components,
in Original or Modified Versions, may be sold by itself.

2) Original or Modified Versions of the Font Software may be bundled,
redistributed and/or sold with any software, provided that each copy
contains the above copyright notice and this license. These can be
included either as stand-alone text files, human-readable headers or
in the appropriate machine-readable metadata fields within text or
binary files as long as those fields can be easily viewed by the user.

3) No Modified Version of the Font Software may use the Reserved Font
Name(s) unless explicit written permission is granted by the corresponding
Copyright Holder. This restriction only applies to the primary font name as
presented to the users.

4) The name(s) of the Copyright Holder(s) or the Author(s) of the Font
Software shall not be used to promote, endorse or advertise any
Modified Version, except to acknowledge the contribution(s) of the
Copyright Holder(s) and the Author(s) or with their explicit written
permission.

5) The Font Software, modified or unmodified, in part or in whole,
must be distributed entirely under this license, and must not be
distributed under any other license. The requirement for fonts to
remain under this license does not apply to any document created
using the Font Software.

TERMINATION
This license becomes null and void if any of the above conditions are
not met.

DISCLAIMER
THE FONT SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO ANY WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT
OF COPYRIGHT, PATENT, TRADEMARK, OR OTHER RIGHT. IN NO EVENT SHALL THE
COPYRIGHT HOLDER BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY,
INCLUDING ANY GENERAL, SPECIAL, INDIRECT, INCIDENTAL, OR CONSEQUENTIAL
DAMAGES, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
FROM, OUT OF THE USE OR INABILITY TO USE THE FONT SOFTWARE OR FROM
OTHER DEALINGS IN THE FONT SOFTWARE.
~~~

## MIT

~~~text
Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
~~~

## Apache-2.0

~~~text

                                 Apache License
                           Version 2.0, January 2004
                        http://www.apache.org/licenses/

   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION

   1. Definitions.

      "License" shall mean the terms and conditions for use, reproduction,
      and distribution as defined by Sections 1 through 9 of this document.

      "Licensor" shall mean the copyright owner or entity authorized by
      the copyright owner that is granting the License.

      "Legal Entity" shall mean the union of the acting entity and all
      other entities that control, are controlled by, or are under common
      control with that entity. For the purposes of this definition,
      "control" means (i) the power, direct or indirect, to cause the
      direction or management of such entity, whether by contract or
      otherwise, or (ii) ownership of fifty percent (50%) or more of the
      outstanding shares, or (iii) beneficial ownership of such entity.

      "You" (or "Your") shall mean an individual or Legal Entity
      exercising permissions granted by this License.

      "Source" form shall mean the preferred form for making modifications,
      including but not limited to software source code, documentation
      source, and configuration files.

      "Object" form shall mean any form resulting from mechanical
      transformation or translation of a Source form, including but
      not limited to compiled object code, generated documentation,
      and conversions to other media types.

      "Work" shall mean the work of authorship, whether in Source or
      Object form, made available under the License, as indicated by a
      copyright notice that is included in or attached to the work
      (an example is provided in the Appendix below).

      "Derivative Works" shall mean any work, whether in Source or Object
      form, that is based on (or derived from) the Work and for which the
      editorial revisions, annotations, elaborations, or other modifications
      represent, as a whole, an original work of authorship. For the purposes
      of this License, Derivative Works shall not include works that remain
      separable from, or merely link (or bind by name) to the interfaces of,
      the Work and Derivative Works thereof.

      "Contribution" shall mean any work of authorship, including
      the original version of the Work and any modifications or additions
      to that Work or Derivative Works thereof, that is intentionally
      submitted to Licensor for inclusion in the Work by the copyright owner
      or by an individual or Legal Entity authorized to submit on behalf of
      the copyright owner. For the purposes of this definition, "submitted"
      means any form of electronic, verbal, or written communication sent
      to the Licensor or its representatives, including but not limited to
      communication on electronic mailing lists, source code control systems,
      and issue tracking systems that are managed by, or on behalf of, the
      Licensor for the purpose of discussing and improving the Work, but
      excluding communication that is conspicuously marked or otherwise
      designated in writing by the copyright owner as "Not a Contribution."

      "Contributor" shall mean Licensor and any individual or Legal Entity
      on behalf of whom a Contribution has been received by Licensor and
      subsequently incorporated within the Work.

   2. Grant of Copyright License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      copyright license to reproduce, prepare Derivative Works of,
      publicly display, publicly perform, sublicense, and distribute the
      Work and such Derivative Works in Source or Object form.

   3. Grant of Patent License. Subject to the terms and conditions of
      this License, each Contributor hereby grants to You a perpetual,
      worldwide, non-exclusive, no-charge, royalty-free, irrevocable
      (except as stated in this section) patent license to make, have made,
      use, offer to sell, sell, import, and otherwise transfer the Work,
      where such license applies only to those patent claims licensable
      by such Contributor that are necessarily infringed by their
      Contribution(s) alone or by combination of their Contribution(s)
      with the Work to which such Contribution(s) was submitted. If You
      institute patent litigation against any entity (including a
      cross-claim or counterclaim in a lawsuit) alleging that the Work
      or a Contribution incorporated within the Work constitutes direct
      or contributory patent infringement, then any patent licenses
      granted to You under this License for that Work shall terminate
      as of the date such litigation is filed.

   4. Redistribution. You may reproduce and distribute copies of the
      Work or Derivative Works thereof in any medium, with or without
      modifications, and in Source or Object form, provided that You
      meet the following conditions:

      (a) You must give any other recipients of the Work or
          Derivative Works a copy of this License; and

      (b) You must cause any modified files to carry prominent notices
          stating that You changed the files; and

      (c) You must retain, in the Source form of any Derivative Works
          that You distribute, all copyright, patent, trademark, and
          attribution notices from the Source form of the Work,
          excluding those notices that do not pertain to any part of
          the Derivative Works; and

      (d) If the Work includes a "NOTICE" text file as part of its
          distribution, then any Derivative Works that You distribute must
          include a readable copy of the attribution notices contained
          within such NOTICE file, excluding those notices that do not
          pertain to any part of the Derivative Works, in at least one
          of the following places: within a NOTICE text file distributed
          as part of the Derivative Works; within the Source form or
          documentation, if provided along with the Derivative Works; or,
          within a display generated by the Derivative Works, if and
          wherever such third-party notices normally appear. The contents
          of the NOTICE file are for informational purposes only and
          do not modify the License. You may add Your own attribution
          notices within Derivative Works that You distribute, alongside
          or as an addendum to the NOTICE text from the Work, provided
          that such additional attribution notices cannot be construed
          as modifying the License.

      You may add Your own copyright statement to Your modifications and
      may provide additional or different license terms and conditions
      for use, reproduction, or distribution of Your modifications, or
      for any such Derivative Works as a whole, provided Your use,
      reproduction, and distribution of the Work otherwise complies with
      the conditions stated in this License.

   5. Submission of Contributions. Unless You explicitly state otherwise,
      any Contribution intentionally submitted for inclusion in the Work
      by You to the Licensor shall be under the terms and conditions of
      this License, without any additional terms or conditions.
      Notwithstanding the above, nothing herein shall supersede or modify
      the terms of any separate license agreement you may have executed
      with Licensor regarding such Contributions.

   6. Trademarks. This License does not grant permission to use the trade
      names, trademarks, service marks, or product names of the Licensor,
      except as required for reasonable and customary use in describing the
      origin of the Work and reproducing the content of the NOTICE file.

   7. Disclaimer of Warranty. Unless required by applicable law or
      agreed to in writing, Licensor provides the Work (and each
      Contributor provides its Contributions) on an "AS IS" BASIS,
      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or
      implied, including, without limitation, any warranties or conditions
      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A
      PARTICULAR PURPOSE. You are solely responsible for determining the
      appropriateness of using or redistributing the Work and assume any
      risks associated with Your exercise of permissions under this License.

   8. Limitation of Liability. In no event and under no legal theory,
      whether in tort (including negligence), contract, or otherwise,
      unless required by applicable law (such as deliberate and grossly
      negligent acts) or agreed to in writing, shall any Contributor be
      liable to You for damages, including any direct, indirect, special,
      incidental, or consequential damages of any character arising as a
      result of this License or out of the use or inability to use the
      Work (including but not limited to damages for loss of goodwill,
      work stoppage, computer failure or malfunction, or any and all
      other commercial damages or losses), even if such Contributor
      has been advised of the possibility of such damages.

   9. Accepting Warranty or Additional Liability. While redistributing
      the Work or Derivative Works thereof, You may choose to offer,
      and charge a fee for, acceptance of support, warranty, indemnity,
      or other liability obligations and/or rights consistent with this
      License. However, in accepting such obligations, You may act only
      on Your own behalf and on Your sole responsibility, not on behalf
      of any other Contributor, and only if You agree to indemnify,
      defend, and hold each Contributor harmless for any liability
      incurred by, or claims asserted against, such Contributor by reason
      of your accepting any such warranty or additional liability.

   END OF TERMS AND CONDITIONS

   APPENDIX: How to apply the Apache License to your work.

      To apply the Apache License to your work, attach the following
      boilerplate notice, with the fields enclosed by brackets "[]"
      replaced with your own identifying information. (Don't include
      the brackets!)  The text should be enclosed in the appropriate
      comment syntax for the file format. We also recommend that a
      file or class name and description of purpose be included on the
      same "printed page" as the copyright notice for easier
      identification within third-party archives.

   Copyright [yyyy] [name of copyright owner]

   Licensed under the Apache License, Version 2.0 (the "License");
   you may not use this file except in compliance with the License.
   You may obtain a copy of the License at

       http://www.apache.org/licenses/LICENSE-2.0

   Unless required by applicable law or agreed to in writing, software
   distributed under the License is distributed on an "AS IS" BASIS,
   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
   See the License for the specific language governing permissions and
   limitations under the License.
~~~
