(object_type_definition (name) @symbol.name) @symbol.type
(interface_type_definition (name) @symbol.name) @symbol.interface
(input_object_type_definition (name) @symbol.name) @symbol.type
(enum_type_definition (name) @symbol.name) @symbol.type
(union_type_definition (name) @symbol.name) @symbol.type
(scalar_type_definition (name) @symbol.name) @symbol.type
(object_type_definition
  (fields_definition (field_definition (name) @symbol.name) @symbol.method))
(object_type_extension
  (fields_definition (field_definition (name) @symbol.name) @symbol.method))
(operation_definition (name) @symbol.name) @symbol.function
(fragment_definition (fragment_name (name) @symbol.name)) @symbol.function

(named_type (name) @reference.identifier)
