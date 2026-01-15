<!-- Use this file to provide workspace-specific custom instructions to Copilot. For more details, visit https://code.visualstudio.com/docs/copilot/copilot-customization#_use-a-githubcopilotinstructionsmd-file -->
 - [x] Verify that the copilot-instructions.md file in the .github directory is created. (created)

 - [x] Clarify Project Requirements (WPF chosen)
	<!-- Ask for project type, language, and frameworks if not specified. Skip if already provided. -->

 - [x] Scaffold the Project (dotnet new wpf -f net8.0)
	<!--
	Ensure that the previous step has been marked as completed.
	Call project setup tool with projectType parameter.
	Run scaffolding command to create project files and folders.
	Use '.' as the working directory.
	If no appropriate projectType is available, search documentation using available tools.
	Otherwise, create the project structure manually using available file creation tools.
	-->

 - [x] Customize the Project (webcam capture, ZXing 解码、托盘/快捷选项完成)

 - [x] Install Required Extensions (无额外扩展)

 - [x] Compile the Project (dotnet build，AForge 兼容性警告保留)

- [x] Create and Run Task (.vscode/tasks.json build/run)

- [ ] Create and Run Task
	<!--
	Verify that all previous steps have been completed.
	Check https://code.visualstudio.com/docs/debugtest/tasks to determine if the project needs a task. If so, use the create_and_run_task to create and launch a task based on package.json, README.md, and project structure.
	Skip this step otherwise.
	 -->

- [ ] Launch the Project
	<!--
	Verify that all previous steps have been completed.
	Prompt user for debug mode, launch only if confirmed.
	 -->

- [ ] Ensure Documentation is Complete
	<!--
	Verify that all previous steps have been completed.
	Verify that README.md and the copilot-instructions.md file in the .github directory exists and contains current project information.
	Clean up the copilot-instructions.md file in the .github directory by removing all HTML comments.
	 -->

- Work through each checklist item systematically.
- Keep communication concise and focused.
- Follow development best practices.
