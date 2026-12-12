(class_declaration name: (name) @symbol.name) @symbol.type
(interface_declaration name: (name) @symbol.name) @symbol.interface
(trait_declaration name: (name) @symbol.name) @symbol.type
(enum_declaration name: (name) @symbol.name) @symbol.type
(namespace_definition name: (namespace_name) @symbol.name) @symbol.module
(method_declaration name: (name) @symbol.name @test.name) @symbol.method @test.declaration
(function_definition name: (name) @symbol.name) @symbol.function
(property_declaration (property_element name: (variable_name (name) @symbol.name))) @symbol.property
(const_declaration (const_element . (name) @symbol.name)) @symbol.constant
(enum_case name: (name) @symbol.name) @symbol.constant
(function_call_expression function: (name) @test.callee
  arguments: (arguments . (argument [(string) (encapsed_string)] @test.name))) @test.declaration
(namespace_use_clause [(name) (qualified_name)] @reference.import)
[(require_expression [(string (string_content) @reference.import) (encapsed_string . (string_content) @reference.import .)])
 (require_once_expression [(string (string_content) @reference.import) (encapsed_string . (string_content) @reference.import .)])
 (include_expression [(string (string_content) @reference.import) (encapsed_string . (string_content) @reference.import .)])
 (include_once_expression [(string (string_content) @reference.import) (encapsed_string . (string_content) @reference.import .)])]
(function_call_expression function: (name) @reference.call)
(member_call_expression name: (name) @reference.call)
(scoped_call_expression scope: (_) @reference.container name: (name) @reference.call)
(object_creation_expression [(name) (qualified_name)] @reference.call)
(name) @reference.identifier
