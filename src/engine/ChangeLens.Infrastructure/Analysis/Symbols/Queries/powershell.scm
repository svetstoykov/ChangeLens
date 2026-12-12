(function_statement (function_name) @symbol.name) @symbol.function
(class_statement (simple_name) @symbol.name) @symbol.type
(enum_statement (simple_name) @symbol.name) @symbol.type

(command command_name: (command_name) @test.callee
  command_elements: (command_elements
    . (command_argument_sep) .
    (array_literal_expression . (unary_expression (string_literal) @test.name)))) @test.declaration

(command command_name: (command_name) @test.callee
  command_elements: (command_elements
    (command_parameter) @test.parameter .
    (command_argument_sep) .
    (array_literal_expression . (unary_expression (string_literal) @test.name)))) @test.declaration

(command command_name: (command_name) @reference.call)
(command command_name: (command_name) @reference.import_callee
  command_elements: (command_elements
    . (command_argument_sep) .
    [(generic_token) (array_literal_expression . (unary_expression (string_literal)) .)] @reference.import_target))
(command command_name: (command_name) @reference.import_callee
  command_elements: (command_elements
    (command_parameter) @reference.import_parameter .
    (command_argument_sep) .
    [(generic_token) (array_literal_expression . (unary_expression (string_literal)) .)] @reference.import_target))
