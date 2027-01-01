# Inso Tools (org.duckdns.insomnyawolf.ndmf-tools)

Someday i have to finish writing this

Tools to assist with avatar creation and optimization in a non-destructive way. They work on a copy while the avatar is built, so your project stays as it is.

Needs [Modular Avatar](https://modular-avatar.nadena.dev), [NDMF](https://ndmf.nadena.dev) and ``org.duckdns.insomnyawolf.unnamed-ui-toolkit``. VRCFury is supported, but not needed.

## Tools

Add them with ``Add Component > Inso Tools``, on any object inside the avatar.
To see all of them, select an avatar and use ``Tools > Inso Tools > Create Samples``. The samples are left out of the build.

| Component | What it does |
|---|---|
| Avatar Optimization | Cleans up the animators and makes the synced parameters smaller. Only one per avatar, ``Use Recommended`` turns on the safe options |
| Face Tracking to VRChat Native | Replaces a VRCFaceTracking setup with VRChat's own face tracking. Experimental |
| Automatic Blendshape Sync | Makes the clothes follow the blendshapes of the body that have the same name |
| Move Components To | Moves the components next to it to a bone or another object |
| Dynamic Menu Install Target | Installs the menu of another object at this place |
| Place At Viewpoint | Moves its object to the viewpoint of the avatar |

## Where things are

``Runtime`` has the components, ``Editor`` has what they do in the build and their inspectors, and ``Tests`` has the tests.
All three use the same folders, and the namespace has the name of the folder:

| Folder | What is in it |
|---|---|
| ``Core`` | What every tool needs: headers, base classes, warnings |
| ``AvatarCommon`` | Reads and copies avatars, menus, parameters and animators. Knows nothing about our tools |
| ``AvatarSetup`` | Small tools that move or place things |
| ``BlendshapeSync`` | Automatic Blendshape Sync |
| ``FaceTracking`` | Face Tracking to VRChat Native |
| ``Optimization`` | Avatar Optimization: ``Animators`` and ``Parameters`` |

``Editor/InsoToolsPlugin.cs`` lists every step of the build, in order. It is the best place to start reading.

## Adding a tool

- Give it a folder with the same name in ``Runtime``, ``Editor`` and ``Tests/Editor``
- A tool never uses another one, only ``Core`` and ``AvatarCommon``. What two of them need goes there. Only ``InsoToolsPlugin`` knows all of them
- Keep the editor classes ``internal``, unless someone outside needs them
- Its component inherits from ``InsoComponentBase``, which also makes it appear in the samples
- Add its build steps to ``InsoToolsPlugin``

## Tests

They run from ``Window > General > Test Runner``, in the ``EditMode`` tab. The ones about VRCFury are skipped in projects without it.
If the package isn't in the ``Assets`` folder, add its name to ``testables`` in the project's ``manifest.json``.

## Help needed

Proper tool "branding", i do really suck at it, everything rn are placeholders
