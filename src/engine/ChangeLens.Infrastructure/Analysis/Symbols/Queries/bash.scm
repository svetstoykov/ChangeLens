(function_definition name: (word) @symbol.name @test.name) @symbol.function @test.declaration
(command name: (command_name (word) @reference.import_callee)
  . argument: [(word) (raw_string) (string (string_content))] @reference.import_target)
(command name: (command_name (word) @reference.call))
(variable_name) @reference.identifier
(word) @reference.identifier
