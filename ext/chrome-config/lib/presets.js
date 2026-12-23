(function (global) {
  "use strict";

  const PATH_FRAGMENT_PRESETS = [
    {
      id: "resource-last-segment",
      label: "Resource URL last segment",
      pathFragments: ["resourceUrl.CleanSegments()[^1]"]
    },
    {
      id: "page-segment-plus-ext",
      label: "Page last segment + resource extension",
      pathFragments: ["page.Uri.CleanSegments()[^1] + resourceUrl.Extension()"]
    },
    {
      id: "index-plus-ext",
      label: "Resource index + extension",
      pathFragments: [
        'resourceIndex + (String.IsNullOrEmpty(resourceUrl.Extension()) ? ".unknown" : resourceUrl.Extension())'
      ]
    }
  ];

  function buildResourceRepository(rootFolder, presetId) {
    const preset =
      PATH_FRAGMENT_PRESETS.find((p) => p.id === presetId) || PATH_FRAGMENT_PRESETS[0];
    return {
      type: "filesystem",
      rootFolder: rootFolder || "./downloads",
      pathFragments: [...preset.pathFragments]
    };
  }

  global.ScrapPresets = {
    PATH_FRAGMENT_PRESETS,
    buildResourceRepository
  };
})(typeof globalThis !== "undefined" ? globalThis : window);
